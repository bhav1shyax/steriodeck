#!/usr/bin/env python3
"""Steriodeck Linux player."""
import json
import math
import os
import queue
import random
import shutil
import signal
import subprocess
import sys
import threading
import time
from pathlib import Path

import numpy as np
from PySide6.QtCore import Qt, QRectF, QPointF, QTimer, QSettings
from PySide6.QtGui import QColor, QPainter, QFont, QPixmap, QCursor, QIcon, QFontDatabase, QImage, QPen, QLinearGradient, QPolygonF
from PySide6.QtWidgets import QApplication, QWidget, QMenu, QFileDialog, QMessageBox
from PySide6.QtNetwork import QLocalServer, QLocalSocket
from PySide6.QtMultimedia import QAudioFormat, QAudioSink, QMediaDevices

ROOT = Path(__file__).resolve().parent
FACES = [(ROOT / 'faces' / f'face{i}.txt').read_text().splitlines() for i in range(16)]
TYPES = 'mp3 wav aac wma opus flac ogg m4a mp4 mkv aiff ac3 eac3 ec3 ac4 alac webm mka m4b'.split()
HZ = [32,63,125,250,500,1000,2000,4000,8000,16000]
CURVES = {'Flat':[0]*10,'Rock':[4,4,2,0,-2,-1,1,3,4,3],'Pop':[-1,0,1,2,3,4,3,1,0,-1],
          'Bass':[6,7,5,2,0,0,0,0,0,0],'Club':[5,5,3,0,-1,-2,1,3,5,5],'Voice':[-4,-3,-2,0,3,4,3,1,-2,-3]}
ALIGN = Qt.AlignmentFlag.AlignCenter
VIEWS = ['Spectrum','Mirror','Levels','Peak Hold','Split Stereo','Dot Matrix','VU Meters','LED Meters','Waveform','Constant Q',
         'Prism Columns','Solar Halo','Fan Needles','Pulse Tunnel','Waterfall','Ribbon Wave']
HUES = ['41e4ff','41ead0','80ef90','defa71','ffd465','ff964b','ff707a','ff60c2','bb88ff','738aff']
ZONES = [QColor('#3ddc6a'),QColor('#ffe14a'),QColor('#ff5a4a')]
GRAPHS = {'Waveform':'showwaves=s={w}x{h}:mode=cline:rate=30:colors=white:scale=sqrt',
          'Constant Q':'showcqt=s={w}x{h}:fps=30:axis=0:sono_h=0:count=2'}

def rect(line):
    return QRectF(*map(float,line.split(',')))

def clock(seconds):
    m,s = divmod(int(seconds),60)
    return f'{m:02}:{s:02}'

def pactl(*args):
    try:
        return subprocess.check_output(['pactl',*args],timeout=3,stderr=subprocess.DEVNULL).decode(errors='replace')
    except (OSError,subprocess.SubprocessError):
        return ''

def listing(kind):
    try:
        return json.loads(pactl('-f','json','list',kind) or '[]')
    except ValueError:
        return []

def playing():
    """Playback streams of other apps as (stream id, sink id, app name, process id)."""
    clients={str(c.get('index')):c.get('properties',{}) for c in listing('clients')}
    found=[]
    for row in listing('sink-inputs'):
        props={**clients.get(str(row.get('client')),{}),**row.get('properties',{})}
        pid=props.get('application.process.id') or ''
        if pid==str(os.getpid()):continue
        name=props.get('application.name') or props.get('node.name') or props.get('media.name') or 'Stream'
        found.append((row.get('index'),row.get('sink'),name,int(pid) if pid.isdigit() else 0))
    return found

def inputs():
    """Capture devices as (source name, description), without output monitors."""
    return [(row['name'],row.get('description') or row['name']) for row in listing('sources')
            if row.get('name') and row.get('properties',{}).get('device.class')!='monitor' and not row['name'].endswith('.monitor')]

def sweep():
    """Remove capture sinks left behind by an earlier run."""
    for row in pactl('list','short','modules').splitlines():
        if 'sink_name=steriodeck_' in row:pactl('unload-module',row.split('\t')[0])

def bus(*args):
    try:
        return json.loads(subprocess.check_output(['busctl','--user','--json=short','--timeout=1','call',*args],
                                                  timeout=3,stderr=subprocess.DEVNULL))['data']
    except (OSError,subprocess.SubprocessError,ValueError,KeyError,TypeError):
        return None

def ancestors(pid):
    """A process id with those of its parents."""
    found=set()
    while pid>1 and pid not in found:
        found.add(pid)
        try:pid=int(Path(f'/proc/{pid}/stat').read_text().rsplit(')',1)[1].split()[1])
        except (OSError,ValueError,IndexError):break
    return found

def nowPlaying(app,pids):
    """Track details from the media player (MPRIS) an app publishes, such as a browser's playing tab.

    Returns (title, artist, length, position, playing) with times in seconds, zero when unknown."""
    family=set().union(*map(ancestors,pids)) if pids else set()
    daemon=('org.freedesktop.DBus','/org/freedesktop/DBus','org.freedesktop.DBus')
    player=('/org/mpris/MediaPlayer2','org.freedesktop.DBus.Properties')
    best=None
    try:
        for name in (bus(*daemon,'ListNames') or [[]])[0]:
            if not name.startswith('org.mpris.MediaPlayer2.'):continue
            owner=bus(*daemon,'GetConnectionUnixProcessID','s',name)
            if not (owner and owner[0] in family):
                identity=bus(name,*player,'Get','ss','org.mpris.MediaPlayer2','Identity')
                if app.lower() not in (name+' '+str(identity[0]['data'] if identity else '')).lower():continue
            state=(bus(name,*player,'GetAll','s','org.mpris.MediaPlayer2.Player') or [{}])[0]
            tags=state.get('Metadata',{}).get('data',{})
            title=str(tags.get('xesam:title',{}).get('data','')).strip()
            artist=', '.join(map(str,tags.get('xesam:artist',{}).get('data',[]))).strip()
            active=state.get('PlaybackStatus',{}).get('data')=='Playing'
            length,position=[max(0,float(item.get('data') or 0))/1e6 for item in (tags.get('mpris:length',{}),state.get('Position',{}))]
            if title and (active or not best):best=(title,artist,length,position,active)
            if title and active:break
    except (AttributeError,TypeError,ValueError,IndexError,KeyError):
        pass
    return best

class Scope:
    """Draws the audio it is fed with an FFmpeg visualiser filter and keeps the newest grey frame."""
    def __init__(self,key):
        self.key=key
        name,self.width,self.height=key
        self.frame=None
        self.closed=False
        self.feed=queue.Queue(8)
        graph=GRAPHS[name].format(w=self.width,h=self.height)+',format=gray'
        self.job=subprocess.Popen(['ffmpeg','-nostdin','-v','error','-f','s16le','-ar','48000','-ac','2','-i','pipe:0',
                                   '-filter_complex',graph,'-flush_packets','1','-f','rawvideo','pipe:1'],
                                  stdin=subprocess.PIPE,stdout=subprocess.PIPE,stderr=subprocess.DEVNULL)
        threading.Thread(target=self.write,daemon=True).start()
        threading.Thread(target=self.read,daemon=True).start()

    def push(self,chunk):
        try:self.feed.put_nowait(chunk)
        except queue.Full:pass

    def write(self):
        try:
            while not self.closed:
                try:chunk=self.feed.get(timeout=.5)
                except queue.Empty:continue
                self.job.stdin.write(chunk)
                self.job.stdin.flush()
        except (OSError,ValueError):
            pass

    def read(self):
        size=self.width*self.height
        while True:
            frame=self.job.stdout.read(size)
            if len(frame)<size:break
            self.frame=frame
        self.job.wait()
        for pipe in (self.job.stdin,self.job.stdout):
            try:pipe.close()
            except (OSError,ValueError):pass

    def close(self):
        # FFmpeg waits on its input and would not see a polite request to stop.
        self.closed=True
        if self.job.poll() is None:self.job.kill()

class Stream:
    def __init__(self,path,offset,filters,label=None):
        self.live = label is not None
        self.chunks = queue.Queue(4 if self.live else 14)
        self.cancel = threading.Event()
        self.offset = offset
        self.error = ''
        self.duration = 0
        self.title = label if self.live else path.stem
        self.artist = 'LIVE INPUT' if self.live else path.suffix[1:].upper()
        self.job = None
        threading.Thread(target=self.decode,args=(path,filters),daemon=True).start()

    def close(self):
        self.cancel.set()
        if self.job and self.job.poll() is None:
            self.job.terminate()

    def send(self,chunk):
        while not self.cancel.is_set():
            try:
                self.chunks.put(chunk,timeout=.01 if self.live else .1)
                return
            except queue.Full:
                if self.live:
                    try:self.chunks.get_nowait()
                    except queue.Empty:pass

    def decode(self,path,filters):
        try:
            if self.live:
                source=['-fflags','nobuffer','-f','pulse','-name','Steriodeck','-stream_name','Live input',
                        '-fragment_size','4096','-i',path]
                failure='Input unavailable'
            else:
                source=['-ss',str(self.offset),'-protocol_whitelist','file','-i',str(path),'-map','0:a:0','-vn']
                failure='Decoder unavailable • '+path.suffix[1:].upper()
            cmd=['ffmpeg','-nostdin','-v','error',*source,'-ac','2','-ar','48000','-af',filters,
                 '-flush_packets','1','-f','s16le','pipe:1']
            with subprocess.Popen(cmd,stdout=subprocess.PIPE,stderr=subprocess.DEVNULL) as job:
                self.job=job
                if self.cancel.is_set():
                    job.terminate()
                    return
                if not self.live:threading.Thread(target=self.metadata,args=(path,),daemon=True).start()
                while not self.cancel.is_set():
                    chunk=job.stdout.read(8192)
                    if not chunk:
                        break
                    self.send(chunk)
                if job.wait() and not self.cancel.is_set():
                    self.error=failure
        except OSError:
            self.error='Install FFmpeg'
        finally:
            self.send(None)

    def metadata(self,path):
        try:
            info=subprocess.check_output(['ffprobe','-v','error','-protocol_whitelist','file',
                '-show_entries','format=duration:format_tags=artist,title','-of','default=nw=1',str(path)],
                timeout=6,stderr=subprocess.DEVNULL).decode(errors='replace')
            data=dict(row.split('=',1) for row in info.splitlines() if '=' in row)
            self.title=data.get('TAG:title',self.title)
            self.artist=data.get('TAG:artist',self.artist)
            length=float(data.get('duration',0))
            self.duration=length if np.isfinite(length) and length>0 else 0
        except (OSError,subprocess.SubprocessError,ValueError):
            pass

class Receiver(QWidget):
    def __init__(self):
        super().__init__()
        def addFont(filename, fallback):
            family=QFontDatabase.applicationFontFamilies(QFontDatabase.addApplicationFont(str(ROOT/filename)))
            return family[0] if family else fallback
        self.ui=addFont("GoogleSans.ttf","DejaVu Sans")
        self.display=addFont("Rajdhani-SemiBold.ttf",self.ui)
        self.setFont(QFont(self.ui,11))
        self.setWindowTitle('Steriodeck')
        self.setWindowIcon(QIcon(str(ROOT/'Steriodeck.png')))
        self.setWindowFlag(Qt.WindowType.FramelessWindowHint)
        self.setAttribute(Qt.WidgetAttribute.WA_TranslucentBackground)
        self.settings=QSettings('Steriodeck','Linux')
        self.widget=self.settings.value('widget',False,type=bool)
        self.setWindowFlag(Qt.WindowType.WindowStaysOnBottomHint,self.widget)
        self.hidden=self.settings.value('bar',False,type=bool)
        self.volume=self.settings.value('volume',40,type=int)
        self.levels=self.settings.value('levels',True,type=bool)
        self.muted=self.paused=self.repeat=self.shuffle=False
        self.queue=[]
        self.index=self.view=0
        self.stream=self.sink=self.press=self.live=self.scope=self.wanted=None
        self.pending=b''
        self.done=False
        self.until=0
        self.message=''
        self.device=QMediaDevices.defaultAudioOutput()
        self.boot=time.monotonic()
        self.logo=QPixmap(str(ROOT/"Steriodeck.png"))
        self.bands=np.zeros((2,32))          # spectrum per channel, with the caps that hang above it
        self.target=self.bands.copy()
        self.peaks=self.bands.copy()
        self.age=self.bands.copy()
        self.meter=np.zeros(2)               # loudness per channel, with its held peak
        self.level=self.meter.copy()
        self.held=self.meter.copy()
        self.heldAge=self.meter.copy()
        self.trace=np.zeros(192)             # the latest stretch of waveform, for the ribbon
        self.history=np.zeros((18,32))       # recent spectra, newest first, for the waterfall
        self.ticks=0
        self.bins=np.geomspace(1,1024,33).astype(int)
        self.eq=[0]*10
        self.effects=set()
        self.setAcceptDrops(True)
        self.resize(min(1024,int(self.screen().availableGeometry().width()*.72)),320)
        self.choose(self.settings.value('face',6,type=int))
        self.timer=QTimer(self)
        self.timer.setTimerType(Qt.TimerType.PreciseTimer)
        self.timer.timeout.connect(self.refresh)
        self.timer.start(16)

    def choose(self,i):
        self.face=i%16
        self.settings.setValue('face',self.face)
        name,screen,*keys=FACES[self.face]
        self.name=name
        self.page=0
        self.changed=time.monotonic()
        self.glass=rect(screen)
        self.keys=[]
        for row in keys:
            key,arg,r=row.split('|')
            box=rect(r)
            if not self.glass.contains(box.center()):
                self.keys.append((key,int(float(arg)),box))
        self.art=QPixmap(str(ROOT/'faces'/f'face{self.face}.webp'))
        self.heightUnits=self.art.height()-118
        self.tint=QColor({12:'#ffab45',9:'#64ffa1',3:'#ff6868',5:'#67aaff',8:'#99ffde'}.get(self.face,'#90eaff'))
        dark=(6,19,32)
        self.shades=[QColor(*[round(a+(b-a)*i/255) for a,b in zip(dark,self.tint.getRgb()[:3])]).rgb() for i in range(256)]
        # The same ramp through green, yellow and red, for displays that show strength as colour.
        stops=[(0,dark),(110,ZONES[0].getRgb()[:3]),(190,ZONES[1].getRgb()[:3]),(255,ZONES[2].getRgb()[:3])]
        self.heat=[QColor(*[round(float(np.interp(i,[x for x,_ in stops],[c[k] for _,c in stops]))) for k in range(3)]).rgb() for i in range(256)]
        self.layoutDeck(self.width())
        self.flash(name)

    def layoutDeck(self,width):
        self.top=0 if self.hidden else 48
        area=self.screen().availableGeometry()
        w=min(max(420,width),area.width(),int((area.height()-self.top-16)*1800/self.heightUnits))
        self.resize(w,round(self.heightUnits*w/1800)+self.top)
        self.update()

    def zone(self,part):
        """Colour for a point part of the way up a meter: green, then yellow, then red, or the deck's own colour."""
        if not self.levels:return self.tint
        return ZONES[0] if part<.6 else ZONES[1] if part<.8 else ZONES[2]

    def recolour(self):
        self.levels=not self.levels
        self.settings.setValue('levels',self.levels)
        self.flash('Level colours '+('on' if self.levels else 'off'))

    def flash(self,text):
        self.message=text
        self.until=time.monotonic()+1.25
        self.update()

    def stop(self):
        if self.stream:self.stream.close()
        if self.sink:
            self.sink.reset()
            self.sink.deleteLater()
        self.sink=self.stream=None
        self.pending=b''
        self.done=False

    def position(self):
        if self.live:
            base,since,running=self.live['clock']
            return base+(time.monotonic()-since if running else 0)
        return self.stream.offset+self.sink.processedUSecs()/1e6 if self.stream else 0

    def start(self,index,offset=0):
        self.endLive()
        if not self.queue:
            self.openFiles()
            return
        self.index=index%len(self.queue)
        if self.open():self.stream=Stream(self.queue[self.index],max(0,offset),self.filters())

    def listen(self):
        if self.open():
            self.stream=Stream(self.live['source'],0,self.filters(),self.live['label'])
            self.tag(self.live)

    def tag(self,live):
        stream=self.stream
        if not (stream and stream.live and self.live is live):return
        title,artist,length,position,active=live.get('meta') or (live['label'],'LIVE INPUT',0,0,True)
        stream.title,stream.artist,stream.duration=title,artist or live['label'],length
        # The clock follows the source when it reports a position and otherwise restarts with each new title.
        if position or title!=live.get('title'):live['clock']=(position,time.monotonic(),active)
        elif active!=live['clock'][2]:live['clock']=(self.position(),time.monotonic(),active)
        live['title']=title

    def capture(self,label,source=None,app=None):
        """Play a capture device, or another app's audio routed through a private sink."""
        self.endLive()
        live={'label':label,'source':source,'app':app,'module':'','sink':None,'clock':(0,time.monotonic(),True)}
        if app is not None:
            sweep()
            name=f'steriodeck_{int(time.time())}'
            live['module']=pactl('load-module','module-null-sink','sink_name='+name,
                                 'sink_properties=device.description=Steriodeck-Input').strip()
            ids=[row.split('\t')[0] for row in pactl('list','short','sinks').splitlines() if row.split('\t')[1:2]==[name]]
            if not live['module'].isdigit() or not ids:
                if live['module'].isdigit():pactl('unload-module',live['module'])
                self.flash('Live input unavailable')
                return
            live.update(source=name+'.monitor',sink=int(ids[0]),target=name)
        self.live=live
        if app is not None:threading.Thread(target=self.route,args=(live,),daemon=True).start()
        self.listen()

    def route(self,live):
        while self.live is live:
            pids=set()
            for index,sink,name,pid in playing():
                if name!=live['app']:continue
                if pid:pids.add(pid)
                if sink!=live['sink'] and self.live is live:pactl('move-sink-input',str(index),live['target'])
            live['meta']=nowPlaying(live['app'],pids)
            self.tag(live)
            time.sleep(2)

    def endLive(self):
        live,self.live=self.live,None
        if not live:return
        self.stop()
        if live['module']:
            for index,sink,name,pid in playing():
                if sink==live['sink']:pactl('move-sink-input',str(index),'@DEFAULT_SINK@')
            pactl('unload-module',live['module'])

    def open(self):
        self.stop()
        fmt=QAudioFormat()
        fmt.setChannelCount(2)
        fmt.setSampleRate(48000)
        fmt.setSampleFormat(QAudioFormat.SampleFormat.Int16)
        self.sink=QAudioSink(self.device,fmt,self)
        self.sink.setBufferSize(32768)
        self.adjust(0)
        self.io=self.sink.start()
        if not self.io:
            self.flash('Choose an audio output')
            return False
        self.paused=False
        self.until=0
        return True

    def filters(self):
        items=[f'equalizer=f={hz}:t=o:w=1:g={gain}' for hz,gain in zip(HZ,self.eq) if gain]
        for name,fx in [('Bass','bass=g=5'),('Loud','loudnorm'),('HighPass','highpass=f=80'),('Stage','extrastereo=m=1.6')]:
            if name in self.effects:items.append(fx)
        return ','.join(items) or 'anull'

    def retune(self):
        if self.stream:
            paused=self.paused
            if self.live:self.listen()
            else:self.start(self.index,self.position())
            if paused and self.stream:self.play()

    def play(self):
        if not self.stream:
            if self.live:self.listen()
            else:self.start(self.index)
        elif self.paused:
            self.sink.resume()
            self.paused=False
        else:
            self.sink.suspend()
            self.paused=True
        self.update()

    def pump(self):
        if not self.stream or self.paused:return
        if self.done:
            if self.sink.state().name=='IdleState':
                if self.stream.error or self.live:
                    self.flash(self.stream.error or 'Input ended')
                    self.endLive()
                    self.stop()
                else:self.skip(0 if self.repeat else 1)
            return
        while self.sink.bytesFree()>0:
            if not self.pending:
                try:chunk=self.stream.chunks.get_nowait()
                except queue.Empty:return
                if chunk is None:
                    self.done=True
                    if self.stream.error:
                        self.flash(self.stream.error)
                        self.endLive()
                        self.stop()
                    return
                self.pending=chunk
                self.draw(chunk)
                frames=np.frombuffer(chunk[:len(chunk)//4*4],dtype='<i2').reshape(-1,2)
                if len(frames):
                    spec=np.abs(np.fft.rfft(frames*np.hanning(len(frames))[:,None],2048,axis=0))/33554432
                    self.target=np.clip((20*np.log10(np.maximum(1e-6,np.maximum.reduceat(spec,self.bins[:-1],axis=0)))+66)/60,0,1).T
                    loud=np.sqrt(np.mean(frames.astype(float)**2,axis=0))/32768
                    self.level=np.clip((20*np.log10(np.maximum(1e-6,loud))+45)/45,0,1)
                    mono=frames[:768].mean(1)/32768
                    self.trace=np.interp(np.linspace(0,len(mono)-1,192),np.arange(len(mono)),mono)
            written=self.io.write(self.pending[:self.sink.bytesFree()])
            if written<=0:return
            self.pending=self.pending[written:]

    def draw(self,chunk):
        """Send audio to the FFmpeg visualiser the display asked for, starting or replacing it as needed."""
        if self.scope and self.scope.key!=self.wanted:
            self.scope.close()
            self.scope=None
        if not self.wanted:return
        if not self.scope:
            try:self.scope=Scope(self.wanted)
            except OSError:
                self.view=0
                return
        self.scope.push(chunk)

    def refresh(self):
        self.pump()
        if self.isMinimized():return
        if not self.stream and time.monotonic()>self.until+1 and max(self.bands.max(),self.peaks.max(),self.held.max())<.001:return
        if not self.stream or self.paused:
            self.target.fill(0)
            self.level.fill(0)
            self.trace*=.8
        self.bands+=(self.target-self.bands)*.28
        self.meter+=(self.level-self.meter)*.32
        self.ticks+=1
        if self.ticks%3==0:
            self.history=np.roll(self.history,1,axis=0)
            self.history[0]=self.bands.max(0)
        # A peak holds for about half a second, then falls.
        for now,top,age in ((self.bands,self.peaks,self.age),(self.meter,self.held,self.heldAge)):
            rise=now>=top
            age[:]=np.where(rise,0,age+1)
            top[:]=np.where(rise,now,np.maximum(0,top-(age>35)*.015))
        self.update()

    def adjust(self,step):
        self.volume=min(100,max(0,self.volume+step))
        if step:self.muted=False
        if self.sink:self.sink.setVolume(0 if self.muted else (self.volume/100)**2)
        self.settings.setValue('volume',self.volume)
        self.flash('MUTE' if self.muted else f'VOL {self.volume:02}')

    def skip(self,n):
        if self.live:return
        i=random.randrange(len(self.queue)) if n and self.shuffle and self.queue else self.index+n
        self.start(i)

    def load(self,files):
        paths=[Path(f).resolve() for f in files if Path(f).is_file() and Path(f).suffix.lower()[1:] in TYPES]
        if paths:
            self.queue=paths
            self.start(0)
        else:self.flash('No playable files')

    def openFiles(self):
        names,_=QFileDialog.getOpenFileNames(self,'Open music','','Audio ('+' '.join('*.'+x for x in TYPES)+')')
        if names:self.load(names)

    def folder(self):
        path=QFileDialog.getExistingDirectory(self,'Choose a music folder')
        if path:self.load(sorted(Path(path).rglob('*')))

    def dragEnterEvent(self,e):
        if e.mimeData().hasUrls():e.acceptProposedAction()

    def dropEvent(self,e):
        self.load([url.toLocalFile() for url in e.mimeData().urls() if url.isLocalFile()])

    def bar(self):
        self.hidden=not self.hidden
        self.settings.setValue('bar',self.hidden)
        self.layoutDeck(self.width())

    def pin(self):
        self.widget=not self.widget
        self.settings.setValue('widget',self.widget)
        self.setWindowFlag(Qt.WindowType.WindowStaysOnBottomHint,self.widget)
        if self.hidden!=self.widget:self.bar()
        self.show()

    def output(self,device):
        self.device=device
        self.retune()

    def changeBand(self,i,step):
        self.eq[i]=min(12,max(-12,self.eq[i]+step))
        self.retune()
        self.flash(f'{HZ[i]} HZ   {self.eq[i]:+} dB')

    def menu(self):
        menu=QMenu(self)
        menu.addAction('Open music…',self.openFiles)
        menu.addAction('Open folder…',self.folder)
        live=menu.addMenu('Live input')
        if self.live:live.addAction('Stop live input',lambda:(self.endLive(),self.flash('Live input off')))
        if shutil.which('pactl'):
            apps=sorted({row[2] for row in playing()})
            for name in apps:
                live.addAction(('✓ ' if self.live and self.live['app']==name else '')+name,
                               lambda checked=False,name=name:self.capture(name,app=name))
            if not apps:live.addAction('No apps are playing audio').setEnabled(False)
            live.addSeparator()
            for source,label in inputs():
                live.addAction(('✓ ' if self.live and self.live['source']==source else '')+label,
                               lambda checked=False,source=source,label=label:self.capture(label,source=source))
        else:live.addAction('Needs pactl (PipeWire or PulseAudio)').setEnabled(False)
        queueMenu=menu.addMenu('Queue')
        for i,item in enumerate(self.queue):
            queueMenu.addAction(item.name,lambda checked=False,i=i:self.start(i))
        for label,key in [('Play / Pause','Play'),('Next','Next'),('Previous','Prev'),('Shuffle','Shuffle'),('Repeat','Repeat'),('Mute','Mute')]:
            menu.addAction(label,lambda checked=False,key=key:self.fire(key))
        views=menu.addMenu('Visualization')
        for i,name in enumerate(VIEWS):
            views.addAction(('✓ ' if i==self.view else '')+name,lambda checked=False,i=i:self.switch(i))
        views.addSeparator()
        views.addAction(('✓ ' if self.levels else '')+'Level colours',self.recolour)
        skins=menu.addMenu('Decks')
        for i,face in enumerate(FACES):skins.addAction(face[0],lambda i=i:self.choose(i))
        sound=menu.addMenu('Equalizer')
        for i,name in enumerate(CURVES):sound.addAction(name,lambda i=i:self.fire('Preset',i))
        for i,hz in enumerate(HZ):
            sub=sound.addMenu(f'{hz} Hz   {self.eq[i]:+} dB')
            for step in [-1,1]:sub.addAction(f'{step:+} dB',lambda checked=False,i=i,step=step:self.changeBand(i,step))
        for key in ['Bass','HighPass','Loud','Stage']:
            sound.addAction(('✓ ' if key in self.effects else '')+key,lambda key=key:self.fire(key))
        devices=menu.addMenu('Audio output')
        for device in QMediaDevices.audioOutputs():devices.addAction(device.description(),lambda checked=False,device=device:self.output(device))
        menu.addAction('Show title bar' if self.hidden else 'Hide title bar',self.bar)
        menu.addAction('Leave widget' if self.widget else 'Desktop widget',self.pin)
        menu.addAction('Minimize',self.showMinimized)
        menu.addAction('Exit',self.close)
        menu.exec(QCursor.pos())
        menu.deleteLater()

    def fire(self,key,arg=0):
        if key=='Play':self.play()
        elif key in ('Next','Prev','AlbumNext','AlbumPrev'):self.skip(1 if key.endswith('Next') else -1)
        elif key=='Mute':
            self.muted=not self.muted
            self.adjust(0)
        elif key in ('Up','Down'):self.adjust(4 if key=='Up' else -4)
        elif key in ('Music','Disc','Open','Source'):self.openFiles()
        elif key=='Folder':self.folder()
        elif key in ('Display','Band','Mode','Tilt'):
            self.switch(self.view+1)
        elif key=='Preset':
            label=list(CURVES)[arg%6]
            self.eq=CURVES[label].copy()
            self.retune()
            self.flash('EQ  '+label)
        elif key in ('Bass','HighPass','Stage','Loud'):
            self.effects.symmetric_difference_update([key])
            self.retune()
            self.flash(key+(' ON' if key in self.effects else ' OFF'))
        elif key in ('Shuffle','Repeat'):
            enabled=not getattr(self,key.lower())
            setattr(self,key.lower(),enabled)
            self.flash(key+(' ON' if enabled else ' OFF'))
        else:self.menu()

    def switch(self,view):
        self.view=view%len(VIEWS)
        self.flash(VIEWS[self.view])

    def keyPressEvent(self,e):
        keys=Qt.Key
        actions={keys.Key_F1:self.folder,keys.Key_F7:self.menu,keys.Key_F8:lambda:self.choose(self.face+1),
                 keys.Key_F9:self.bar,keys.Key_Space:self.play,keys.Key_Right:lambda:self.skip(1),
                 keys.Key_Left:lambda:self.skip(-1),keys.Key_Up:lambda:self.adjust(4),
                 keys.Key_Down:lambda:self.adjust(-4),keys.Key_M:lambda:self.fire('Mute'),
                 keys.Key_V:lambda:self.switch(self.view+1)}
        if e.key() in actions:actions[e.key()]()

    def wheelEvent(self,e):
        n=1 if e.angleDelta().y()>0 else -1
        if e.modifiers() & Qt.KeyboardModifier.ControlModifier:self.layoutDeck(self.width()+n*50)
        else:self.adjust(n*3)

    def point(self,e):
        return (e.position()-QRectF(0,self.top,0,0).topLeft())*(1800/self.width())

    def mousePressEvent(self,e):
        if e.button()==Qt.MouseButton.RightButton:
            self.menu()
            return
        x,y=e.position().toTuple()
        if y<self.top:
            button=int((self.width()-x)//44)
            if button<5:[self.close,self.showMinimized,self.menu,lambda:self.choose(self.face+1),lambda:self.choose(self.face-1)][button]()
            else:self.windowHandle().startSystemMove()
            return
        pt=self.point(e)
        self.press=None
        if self.glass.contains(pt):
            if self.face in (1,2,11):
                self.press="Dash",0,self.glass,pt,self.volume
                return
            dx=(pt.x()-self.glass.x())/self.glass.width()
            dy=(pt.y()-self.glass.y())/self.glass.height()
            if dy>.85 and self.stream and self.stream.duration and not self.live:self.start(self.index,self.stream.duration*dx)
            elif dx<.2:self.skip(-1)
            elif dx>.8:self.skip(1)
            else:self.play()
            return
        for key,arg,area in reversed(self.keys):
            if area.contains(pt):
                self.press=key,arg,area,pt,self.volume
                return
        self.windowHandle().startSystemMove()

    def mouseMoveEvent(self,e):
        if self.press and self.press[0]=='Knob':
            key,arg,area,start,value=self.press
            delta=self.point(e)-start
            self.adjust(value+round((delta.x()-delta.y())*.24)-self.volume)

    def mouseReleaseEvent(self,e):
        if not self.press:return
        key,arg,r,start,value=self.press
        self.press=None
        if key=='Dash':
            delta=self.point(e).x()-start.x()
            x=(start.x()-r.x())/r.width()
            y=(start.y()-r.y())/r.height()
            if abs(delta)>r.width()*.08 or x<.11:
                self.page=(self.page+(1 if delta<=0 else -1))%3
                self.changed=time.monotonic()
                self.flash(['Now playing','Apps','Queue'][self.page])
            elif self.page==1:
                action=['Music','Folder','Equalizer','Shuffle','Repeat','Menu'][min(2,int((x-.11)/.89*3))+3*int(y>.5)]
                self.fire(action)
                if action in ('Music','Folder'):self.page=0
            elif self.page==2:
                if self.queue:self.start((self.index+min(4,int(y*5)))%len(self.queue))
                else:self.openFiles()
                self.page=0
            elif y>.87 and self.stream and self.stream.duration and not self.live:self.start(self.index,x*self.stream.duration)
            elif x<.33:self.skip(-1)
            elif x>.8:self.skip(1)
            else:self.play()
            return
        if key=='Knob' and self.volume!=value:return
        if r.contains(self.point(e)):self.fire(key,arg)

    def paintEvent(self,event):
        p=QPainter(self)
        p.setRenderHint(QPainter.RenderHint.SmoothPixmapTransform)
        if time.monotonic()-self.boot<.85:
            width=self.width()*.55
            p.fillRect(self.rect(),QColor('#080a0d'))
            p.drawPixmap(QRectF((self.width()-width)/2,(self.height()-width*.083)/2,width,width*.083),self.logo,QRectF(self.logo.width()*.058,self.logo.height()*.435,self.logo.width()*.884,self.logo.height()*.13))
            return
        if self.top:
            p.fillRect(0,0,self.width(),self.top,QColor('#16191f'))
            p.setPen(QColor('#edf5ff'))
            p.setFont(QFont(self.ui,10))
            p.drawText(QRectF(14,0,self.width()-235,self.top),Qt.AlignmentFlag.AlignVCenter,'Steriodeck   /   '+self.name)
            for j,label in enumerate(['×','–','SET','›','‹']):
                p.setFont(QFont(self.ui,10 if j==2 else 15))
                p.drawText(QRectF(self.width()-44*(j+1),0,44,self.top),ALIGN,label)
        p.translate(0,self.top)
        p.scale(self.width()/1800,self.width()/1800)
        p.drawPixmap(QRectF(0,0,1800,self.heightUnits),self.art,QRectF(32,78,1800,self.heightUnits))
        if self.face==11:
            panel=QRectF(761,1399,646,124)
            p.fillRect(panel,QColor('#081222'))
            p.setPen(self.tint)
            p.setFont(QFont(self.display,38))
            p.drawText(panel,ALIGN,'LIVE' if self.live else 'LOCAL')
        p.setClipRect(self.glass)
        p.fillRect(self.glass,QColor('#040e18'))
        p.translate(self.glass.topLeft())
        w,h=self.glass.width(),self.glass.height()
        p.setPen(self.tint)
        title=self.stream.title if self.stream else 'OPEN MUSIC'
        artist=self.stream.artist if self.stream else 'F1   /   CHOOSE FOLDER'
        if time.monotonic()<self.until:title=self.message
        def text(x,y,width,height,value):
            font=QFont(self.display)
            font.setWeight(QFont.Weight.DemiBold)
            font.setPixelSize(max(11,int(min(height*.84,width/(max(len(value),1)*.61)))))
            p.setFont(font)
            p.drawText(QRectF(x,y,width,height),ALIGN,value)
        if self.face in (1,2,11):
            progress=max(0,1-(time.monotonic()-self.changed)*4)**3
            p.fillRect(QRectF(0,0,w*.1,h),QColor('#122235'))
            text(0,h*.4,w*.1,h*.1,'APP')
            p.translate(w*.11+progress*w*.14,0)
            w*=.89
            if self.page==1:
                for i,app in enumerate(['Music','Folder','EQ','Shuffle','Repeat','Settings']):
                    x,y=(i%3)*w/3,(i//3)*h/2
                    p.setBrush(QColor(['#d32a59','#147ed2','#7545cb','#037261','#c95c0c','#40526a'][i]))
                    p.setPen(Qt.PenStyle.NoPen)
                    p.drawRoundedRect(QRectF(x+w*.06,y+h*.06,w*.21,h*.33),h*.07,h*.07)
                    p.setPen(QColor('white'))
                    text(x+w*.07,y+h*.15,w*.19,h*.14,app)
                p.end()
                return
            if self.page==2:
                if not self.queue:text(0,h*.4,w,h*.1,'OPEN FOLDER')
                for i in range(min(5,len(self.queue))):
                    text(0,h*i*.2,w,h*.14,self.queue[(self.index+i)%len(self.queue)].stem[:48])
                p.end()
                return
        large=h>w*.35
        area=w if large else w*.64
        text(0,h*.035,area,h*.25,title.upper()[:40])
        text(0,h*.30,area,h*.16,artist.upper()[:50])
        text(0,h*.48 if not large else h*.76,area,h*.17,
             ('II ' if self.paused else '')+clock(self.position())+' / '+clock(self.stream.duration if self.stream else 0)+'   VOL '+str(0 if self.muted else self.volume))
        start=w*.06 if large else area
        bw=(w-start-w*.055)/32
        bh=h*(.258 if large else .64)
        top=h*(.48 if large else .1)
        self.wanted=None
        view=VIEWS[self.view]
        panel=QRectF(start,top,bw*31.8,bh*.98)
        dim,hot,back,pale,gold=QColor('#182632'),QColor('#ff5a4a'),QColor('#061320'),QColor('#f4fbff'),QColor('#ffe14a')
        if self.levels:gold=pale       # a yellow cap would vanish among yellow segments
        heat=self.heat if self.levels else self.shades
        if view in GRAPHS:
            # FFmpeg draws these. Ask for frames near the panel's size on screen and tint them to the deck.
            ratio=self.width()/1800*self.devicePixelRatioF()
            self.wanted=(view,*[max(48,min(640,round(side*ratio/16)*16)) for side in (panel.width(),panel.height())])
            scope=self.scope
            frame=scope.frame if scope and scope.key==self.wanted and self.stream else None
            p.fillRect(panel,back)
            if frame:
                image=QImage(frame,scope.width,scope.height,scope.width,QImage.Format.Format_Indexed8)
                image.setColorTable(heat if view=='Constant Q' else self.shades)
                p.drawImage(panel,image)
        elif view=='VU Meters':
            for k,name in enumerate('LR'):
                box=QRectF(panel.x()+k*panel.width()*.51,panel.y(),panel.width()*.49,panel.height())
                p.save()
                p.setClipRect(box,Qt.ClipOperation.IntersectClip)
                p.fillRect(box,back)
                # The needle turns about a point below the window, far enough for the scale to span its width.
                reach=box.width()*.44
                rise=min(box.height()*.55,reach*.466)
                length=(reach*reach+rise*rise)/(2*rise)
                pivot=QPointF(box.center().x(),box.y()+box.height()*.2+length)
                swing=math.asin(min(1,reach/length))
                def along(turn,scale):
                    return pivot+QPointF(math.sin(turn),-math.cos(turn))*length*scale
                for n in range(11):
                    p.setPen(QPen(hot if n>7 else self.zone(n/10),box.height()*.025))
                    p.drawLine(along(swing*(n/5-1),1-.12*box.height()/length),along(swing*(n/5-1),1))
                p.setPen(self.tint)
                text(box.x(),box.y()+box.height()*.04,box.width()*.14,box.height()*.3,name)
                p.setPen(QPen(pale,box.height()*.03))
                p.drawLine(pivot,along(swing*(self.meter[k]*2-1),1))
                p.restore()
        elif view=='LED Meters':
            count,row,label=24,panel.height()/2,panel.width()*.07
            seg=(panel.width()-label)/count
            for k,name in enumerate('LR'):
                y=panel.y()+k*row
                text(panel.x(),y+row*.1,label,row*.7,name)
                peak=min(count-1,int(self.held[k]*count)) if self.held[k]>.03 else -1
                for j in range(count):
                    lit=j<self.meter[k]*count
                    p.fillRect(QRectF(panel.x()+label+j*seg,y+row*.15,seg*.75,row*.6),gold if j==peak else (hot if j>=count-4 else self.zone(j/count)) if lit else dim)
        elif view in ('Prism Columns','Solar Halo','Fan Needles','Pulse Tunnel','Waterfall','Ribbon Wave'):
            # These follow the Windows edition's light show, drawn in the deck's colour.
            p.save()
            p.setClipRect(panel,Qt.ClipOperation.IntersectClip)
            p.setRenderHint(QPainter.RenderHint.Antialiasing)
            p.fillRect(panel,back)
            cols=self.bands.max(0)
            pw,ph=panel.width(),panel.height()
            centre=panel.center()
            if view=='Prism Columns':
                for i,v in enumerate(cols):
                    bar=QRectF(panel.x()+i*pw/32,panel.bottom()-ph*v,pw/32*.78,ph*v)
                    fade=QLinearGradient(bar.topLeft(),bar.bottomLeft())
                    fade.setColorAt(0,QColor('#'+HUES[i*10//32]))
                    fade.setColorAt(1,QColor('#193d77'))
                    p.fillRect(bar,fade)
            elif view=='Waterfall':
                for y,row in enumerate(self.history):
                    for i,v in enumerate(row):
                        if v>.02:p.fillRect(QRectF(panel.x()+i*pw/32,panel.y()+y*ph/18,pw/33,ph/19),QColor(heat[int(v*255)]))
            elif view=='Ribbon Wave':
                for j in range(3):
                    tone=QColor(self.tint)
                    tone.setAlphaF(1-j*.33)
                    p.setPen(QPen(tone,max(1.5,ph*.03)))
                    wave=np.tanh(self.trace[6*j:6*j+180]*4)*ph*.46*(1-j*.21)
                    p.drawPolyline(QPolygonF([QPointF(panel.x()+i*pw/179,centre.y()-v) for i,v in enumerate(wave)]))
            elif view=='Pulse Tunnel':
                p.setBrush(Qt.BrushStyle.NoBrush)
                for i in range(0,32,3):
                    grow=(i+cols[i]*3)/35
                    p.setPen(QPen(self.zone(cols[i]),ph*(.012+cols[i]*.05)))
                    p.drawEllipse(centre,pw/2*grow,ph/2*grow)
            else:
                # The halo is a ring around the centre; the fan opens upward from the bottom edge.
                halo=view=='Solar Halo'
                tall=ph*(.46 if halo else .94)
                wide=min(pw*.47,tall*4) if halo else pw*.48
                base=centre if halo else QPointF(centre.x(),panel.bottom())
                for i,v in enumerate(cols):
                    p.setPen(QPen(self.zone(v),max(2,ph*.022),Qt.PenStyle.SolidLine,Qt.PenCapStyle.RoundCap))
                    turn=i*math.pi/16 if halo else math.pi*(1+i/31)
                    ray=QPointF(math.cos(turn)*wide,math.sin(turn)*tall)
                    inner,outer=(.44,.44+.55*v) if halo else (0,v)
                    p.drawLine(base+ray*inner,base+ray*outer)
            p.restore()
            p.setPen(self.tint)
        elif view=='Dot Matrix':
            rows=7
            high=panel.height()/rows
            count=min(32,max(8,int(panel.width()/high)))
            wide=panel.width()/count
            cols=np.maximum.reduceat(self.bands.max(0),np.linspace(0,32,count+1).astype(int)[:-1])
            p.setPen(Qt.PenStyle.NoPen)
            for i,v in enumerate(cols):
                for j in range(rows):
                    p.setBrush(self.zone(j/rows) if j<v*rows else dim)
                    p.drawRoundedRect(QRectF(panel.x()+i*wide+wide*.11,panel.y()+(rows-1-j)*high+high*.11,wide*.78,high*.78),high*.18,high*.18)
            p.setPen(self.tint)
        else:
            left,right=self.bands
            if view=='Mirror':cols=left[np.abs(np.arange(32)*2-31)]
            elif view=='Levels':cols=np.repeat(left.reshape(4,8).max(1),8)
            elif view=='Split Stereo':cols=np.concatenate([left.reshape(16,2).max(1)[::-1],right.reshape(16,2).max(1)])
            else:cols=left
            caps=self.peaks[0] if view=='Peak Hold' else np.zeros(32)
            for i,v in enumerate(cols):
                cap=min(11,int(caps[i]*12)) if caps[i]>.05 else -1
                for j in range(12):
                    p.fillRect(QRectF(start+i*bw,top+bh*(11-j)/12,bw*.8,bh*.78/12),gold if j==cap else self.zone(j/12) if j<v*12 else dim)
        if not large:text(0,h*.71,area,h*.14,'<<     PLAY / PAUSE     >>')
        p.fillRect(QRectF(w*.04,h*.95,w*.92,h*.02),QColor('#1a3548'))
        if self.stream and self.stream.duration:
            p.fillRect(QRectF(w*.04,h*.95,w*.92*self.position()/self.stream.duration,h*.02),self.tint)
        p.end()

    def showEvent(self,e):
        super().showEvent(e)
        self.update()

    def closeEvent(self,e):
        if self.scope:self.scope.close()
        self.endLive()
        self.stop()
        e.accept()

def main():
    app=QApplication(sys.argv)
    socket=QLocalSocket()
    identity='steriodeck-'+str(os.getuid())
    socket.connectToServer(identity)
    if socket.waitForConnected(500):
        socket.disconnectFromServer()
        return
    server=QLocalServer()
    server.setSocketOptions(QLocalServer.SocketOption.UserAccessOption)
    if not server.listen(identity):
        if socket.error().name!='ConnectionRefusedError':return
        QLocalServer.removeServer(identity)
        if not server.listen(identity):return
    sweep()
    window=Receiver()
    for number in (signal.SIGINT,signal.SIGTERM):signal.signal(number,lambda *_:app.quit())
    def restore():
        server.nextPendingConnection().deleteLater()
        window.showNormal()
        window.raise_()
        window.activateWindow()
    server.newConnection.connect(restore)
    if not shutil.which('ffmpeg'):
        QMessageBox.warning(window,'Steriodeck','Install ffmpeg using your distribution package manager to enable playback.')
    if sys.argv[1:]:window.load(sys.argv[1:])
    window.show()
    app.exec()
    window.endLive()
    server.close()

if __name__=='__main__':
    main()

