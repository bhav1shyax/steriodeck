#!/usr/bin/env python3
"""Steriodeck Linux player."""
import os
import queue
import random
import shutil
import subprocess
import sys
import threading
import time
from pathlib import Path

import numpy as np
from PySide6.QtCore import Qt, QRectF, QTimer, QSettings
from PySide6.QtGui import QColor, QPainter, QFont, QPixmap, QCursor, QIcon, QFontDatabase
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

def rect(line):
    return QRectF(*map(float,line.split(',')))

def clock(seconds):
    m,s = divmod(int(seconds),60)
    return f'{m:02}:{s:02}'

class Stream:
    def __init__(self,path,offset,filters):
        self.chunks = queue.Queue(14)
        self.cancel = threading.Event()
        self.offset = offset
        self.error = ''
        self.duration = 0
        self.title = path.stem
        self.artist = path.suffix[1:].upper()
        self.job = None
        threading.Thread(target=self.decode,args=(path,filters),daemon=True).start()

    def close(self):
        self.cancel.set()
        if self.job and self.job.poll() is None:
            self.job.terminate()

    def send(self,chunk):
        while not self.cancel.is_set():
            try:
                self.chunks.put(chunk,timeout=.1)
                return
            except queue.Full:
                pass

    def decode(self,path,filters):
        try:
            cmd=['ffmpeg','-nostdin','-v','error','-ss',str(self.offset),'-protocol_whitelist','file',
                 '-i',str(path),'-map','0:a:0','-vn','-ac','2','-ar','48000','-af',filters,
                 '-f','s16le','pipe:1']
            with subprocess.Popen(cmd,stdout=subprocess.PIPE,stderr=subprocess.DEVNULL) as job:
                self.job=job
                if self.cancel.is_set():
                    job.terminate()
                    return
                threading.Thread(target=self.metadata,args=(path,),daemon=True).start()
                while not self.cancel.is_set():
                    chunk=job.stdout.read(8192)
                    if not chunk:
                        break
                    self.send(chunk)
                if job.wait() and not self.cancel.is_set():
                    self.error='Decoder unavailable • '+path.suffix[1:].upper()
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
        self.muted=self.paused=self.repeat=self.shuffle=False
        self.queue=[]
        self.index=self.view=0
        self.stream=self.sink=self.press=None
        self.pending=b''
        self.done=False
        self.until=0
        self.message=''
        self.device=QMediaDevices.defaultAudioOutput()
        self.boot=time.monotonic()
        self.logo=QPixmap(str(ROOT/"Steriodeck.png"))
        self.bands=np.zeros(32)
        self.target=self.bands.copy()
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
        self.layoutDeck(self.width())
        self.flash(name)

    def layoutDeck(self,width):
        self.top=0 if self.hidden else 48
        area=self.screen().availableGeometry()
        w=min(max(420,width),area.width(),int((area.height()-self.top-16)*1800/self.heightUnits))
        self.resize(w,round(self.heightUnits*w/1800)+self.top)
        self.update()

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
        return self.stream.offset+self.sink.processedUSecs()/1e6 if self.stream else 0

    def start(self,index,offset=0):
        if not self.queue:
            self.openFiles()
            return
        self.stop()
        self.index=index%len(self.queue)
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
            return
        self.stream=Stream(self.queue[self.index],max(0,offset),self.filters())
        self.paused=False
        self.until=0

    def filters(self):
        items=[f'equalizer=f={hz}:t=o:w=1:g={gain}' for hz,gain in zip(HZ,self.eq) if gain]
        for name,fx in [('Bass','bass=g=5'),('Loud','loudnorm'),('HighPass','highpass=f=80'),('Stage','extrastereo=m=1.6')]:
            if name in self.effects:items.append(fx)
        return ','.join(items) or 'anull'

    def retune(self):
        if self.stream:
            paused=self.paused
            self.start(self.index,self.position())
            if paused and self.stream:self.play()

    def play(self):
        if not self.stream:self.start(self.index)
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
                if self.stream.error:
                    self.flash(self.stream.error)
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
                        self.stop()
                    return
                self.pending=chunk
                samples=np.frombuffer(chunk,dtype='<i2')[::2]
                spec=np.abs(np.fft.rfft(samples*np.hanning(len(samples)),2048))/33554432
                self.target=np.clip((20*np.log10(np.maximum(1e-6,np.maximum.reduceat(spec,self.bins[:-1])))+66)/60,0,1)
            written=self.io.write(self.pending[:self.sink.bytesFree()])
            if written<=0:return
            self.pending=self.pending[written:]

    def refresh(self):
        self.pump()
        if self.isMinimized():return
        if not self.stream and time.monotonic()>self.until+1 and self.bands.max()<.001:return
        if not self.stream or self.paused:self.target.fill(0)
        self.bands+=(self.target-self.bands)*.28
        self.update()

    def adjust(self,step):
        self.volume=min(100,max(0,self.volume+step))
        if step:self.muted=False
        if self.sink:self.sink.setVolume(0 if self.muted else (self.volume/100)**2)
        self.settings.setValue('volume',self.volume)
        self.flash('MUTE' if self.muted else f'VOL {self.volume:02}')

    def skip(self,n):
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
        queueMenu=menu.addMenu('Queue')
        for i,item in enumerate(self.queue):
            queueMenu.addAction(item.name,lambda checked=False,i=i:self.start(i))
        for label,key in [('Play / Pause','Play'),('Next','Next'),('Previous','Prev'),('Shuffle','Shuffle'),('Repeat','Repeat'),('Mute','Mute'),('Visualization','Display')]:
            menu.addAction(label,lambda checked=False,key=key:self.fire(key))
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
            self.view=(self.view+1)%3
            self.flash(['Spectrum','Mirror','Levels'][self.view])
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

    def keyPressEvent(self,e):
        keys=Qt.Key
        actions={keys.Key_F1:self.folder,keys.Key_F7:self.menu,keys.Key_F8:lambda:self.choose(self.face+1),
                 keys.Key_F9:self.bar,keys.Key_Space:self.play,keys.Key_Right:lambda:self.skip(1),
                 keys.Key_Left:lambda:self.skip(-1),keys.Key_Up:lambda:self.adjust(4),
                 keys.Key_Down:lambda:self.adjust(-4),keys.Key_M:lambda:self.fire('Mute')}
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
            if dy>.85 and self.stream and self.stream.duration:self.start(self.index,self.stream.duration*dx)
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
            elif y>.87 and self.stream and self.stream.duration:self.start(self.index,x*self.stream.duration)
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
            p.drawText(panel,ALIGN,'LOCAL')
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
        for i,v in enumerate(self.bands):
            if self.view==1:v=self.bands[abs(i*2-31)]
            if self.view==2:v=max(self.bands[(i//8)*8:(i//8+1)*8])
            for j in range(12):
                p.fillRect(QRectF(start+i*bw,top+bh*(11-j)/12,bw*.8,bh*.78/12),self.tint if j<v*12 else QColor('#182632'))
        if not large:text(0,h*.71,area,h*.14,'<<     PLAY / PAUSE     >>')
        p.fillRect(QRectF(w*.04,h*.95,w*.92,h*.02),QColor('#1a3548'))
        if self.stream and self.stream.duration:
            p.fillRect(QRectF(w*.04,h*.95,w*.92*self.position()/self.stream.duration,h*.02),self.tint)
        p.end()

    def showEvent(self,e):
        super().showEvent(e)
        self.update()

    def closeEvent(self,e):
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
    window=Receiver()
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
    server.close()

if __name__=='__main__':
    main()

