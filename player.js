const $=id=>document.getElementById(id)
const accents = [ ['Ice',206], ['Mint',159], ['Amber',35], ['Lilac',265], ['Rose',340], ['Lime',90] ]
let accentIndex=0, displayTint, waveHue
function applyAccent(index) {
  accentIndex=index
  const [name,hue]=accents[index]
  document.documentElement.style.setProperty('--hue',hue+'deg')
  displayTint='hsl('+hue+' 100% 73%)'
  waveHue=hue
  $('accent').title='Accent · '+name+' (click to change)'
  $('accent').setAttribute('aria-label','Change site accent, currently '+name)
}
try {accentIndex=Number(localStorage.getItem('stereo.hue'))} catch {}
applyAccent(Number.isInteger(accentIndex)&&accents[accentIndex]?accentIndex:0)
$('accent').onclick=()=>{
  applyAccent((accentIndex+1)%accents.length)
  try {localStorage.setItem('stereo.hue',accentIndex)} catch {}
}
const tracks=['Midnight Drive','Coastline','Afterglow']
let channels=[]; const rmsData=new Float32Array(1024)
let track=0,volume=45,muted=false,mode=0,playing=false,ctx,gain,analyser,source,local,offset=0,start=0,notice='',until=0,loop=true
const samples=new Map(), data=new Uint8Array(512), signal=new Uint8Array(1024)
function compose(id){
 if(samples.has(id))return samples.get(id)
 const beat=[.48,.54,.42][id],rate=32000,len=beat*32
 const buffer=ctx.createBuffer(2,Math.round(rate*len),rate)
 for(let c=0;c<2;c++){
  const a=buffer.getChannelData(c)
  for(let i=0;i<a.length;i++){
   const t=i/rate,n=Math.floor(t/beat),u=t%beat,v=t%(beat/2),k=Math.floor(t*2/beat)
   const f=[55,65.406,49][id]*2**([0,-4,3,-2,0,7,3,5][n>>2]/12)
   const phase=Math.PI*2*f, note=[1,1.5,2,2.375,3,2,1.5,2.375][(k+c*3+id)%8]
   const bass=Math.sin(phase*u)*.27*Math.exp(-u*3)
   const arp=Math.sin(phase*note*4*v)*.13*Math.exp(-v*16)*Math.min(1,v*180)
   const kick=.48*Math.sin(290*u+22*(1-Math.exp(-u*37)))*Math.exp(-u*15)
   const noise=(Math.random()-.5)*(.14*Math.exp(-v*95)+(n%2)*.33*Math.exp(-u*25))
   const chord=[2,2.375,3].reduce((s,m)=>s+Math.sin(phase*m*(1+c*.002)*t),0)*.05*Math.sin(Math.PI*(t%(4*beat))/(4*beat))
   a[i]=(bass+arp+kick+noise+chord)*Math.min(1,(beat-u)*150)
  }
 }
 samples.set(id,buffer);return buffer
}
function init(){
 if(!ctx){
  ctx=new AudioContext()
  gain=ctx.createGain();analyser=ctx.createAnalyser();analyser.fftSize=1024
  gain.connect(analyser).connect(ctx.destination);level(volume,false)
  const split=ctx.createChannelSplitter(2);gain.connect(split)
  channels=[0,1].map(i=>{const meter=ctx.createAnalyser();meter.fftSize=1024;split.connect(meter,i);return meter})
 }
 return ctx.resume()
}
function message(s){notice=s;until=performance.now()+1600;$('hint').textContent=s}
function level(n,show=true){
 volume=Math.round(Math.max(0,Math.min(100,n)))
 $('knob').style.transform='rotate('+((volume-50)*2.7)+'deg)'
 $('knob').setAttribute('aria-valuenow',muted?0:volume)
 if(gain)gain.gain.setTargetAtTime(muted?0:volume/100,ctx.currentTime,.012)
 if(show)message(muted?'Muted':'Volume '+volume+'%')
}
function mute(){muted=!muted;level(volume)}
function render(){
 $('play').textContent=playing?'Ⅱ　Pause stereo':'▶　Play stereo'
 $('song').textContent=tracks[track]+(playing?'  Ⅱ':'  ▶')
}
function position(){return playing?(ctx.currentTime-start)%source.buffer.duration:offset}
function stop(){
 if(playing){offset=position();source.onended=null;source.stop()}
 playing=false;render()
}
function run(){
 init();source=ctx.createBufferSource();source.buffer=track===3?local:compose(track)
 source.loop=loop;source.connect(gain);source.onended=()=>{playing=false;offset=0;render()}
 source.start(0,offset);start=ctx.currentTime-offset;playing=true;render()
}
function toggle(){if(playing)stop();else run();message(playing?'Playing':'Paused')}
function select(n){stop();track=(n+tracks.length)%tracks.length;offset=0;run();message(tracks[track])}
$('play').onclick=$('song').onclick=toggle
$('prev').onclick=()=>select(track-1);$('next').onclick=()=>select(track+1)
$('load').onclick=()=>$('file').click()
$('file').onchange=async e=>{
 const f=e.target.files[0];if(!f)return
 try{await init();local=await ctx.decodeAudioData(await f.arrayBuffer());tracks[3]=f.name;select(3)}
 catch{message('Try a shorter MP3 or WAV file.')}
 e.target.value=''
}
const dial=$('knob')
let drag
dial.onpointerdown=e=>{dial.setPointerCapture(e.pointerId);drag={y:e.clientY,v:volume,moved:false}}
dial.onpointermove=e=>{if(drag&&Math.abs(e.clientY-drag.y)>2){drag.moved=true;muted=false;level(drag.v+drag.y-e.clientY)}}
dial.onpointerup=()=>{if(drag&&!drag.moved)mute();drag=null}
dial.onpointercancel=()=>drag=null
dial.onwheel=e=>{e.preventDefault();muted=false;level(volume-3*Math.sign(e.deltaY))}
dial.onkeydown=e=>{if(e.key.startsWith('Arrow')){e.preventDefault();muted=false;level(volume+(['ArrowUp','ArrowRight'].includes(e.key)?5:-5))}}
function key(name,x,y,w,h,fn){
 const b=document.createElement('button');b.title=name;b.setAttribute('aria-label',name);b.onclick=fn
 Object.assign(b.style,{left:(x-w/2-32)/18+'%',top:(y-h/2-78)/5.36+'%',width:w/18+'%',height:h/5.36+'%'})
 document.querySelector('.deck').append(b)
}
const modes=['ANALOG VU','SPECTRUM','WAVEFORM']
key('Restart',212,363,74,74,()=>select(track))
key('Play or pause',309,363,74,74,toggle)
key('Repeat',408,363,74,74,()=>{loop=!loop;if(source)source.loop=loop;message(loop?'Repeat on':'Repeat off')})
key('Mute',113,486,60,36,mute)
key('Load local audio',1069,522,95,48,$('load').onclick)
key('Display mode',1210,522,95,48,()=>{mode=(mode+1)%3;message(modes[mode])})
key('Change track',1350,522,95,48,$('next').onclick)
key('Previous',1492,522,95,48,$('prev').onclick)
key('Next',1632,522,95,48,$('next').onclick)
level(45,false);render()
const lcd=$('lcd').getContext('2d'),wave=$('wave').getContext('2d'),bars=$('bars').getContext('2d')
const reduce=matchMedia('(prefers-reduced-motion: reduce)')
function line(g,x,y,a,b,color,width=2){
 g.strokeStyle=color;g.lineWidth=width;g.beginPath();g.moveTo(x,y);g.lineTo(a,b);g.stroke()
}
function vu(x,amp){
 for(let i=0;i<=40;i++){
  let a=(i-20)*.018
  const px=r=>x+Math.sin(a)*r,py=r=>410-Math.cos(a)*r
  const color=i>34?'#ffae51':displayTint
  line(lcd,px(355),py(355),px(361),py(361),color,5)
  line(lcd,px(366),py(366),px(i%5?372:381),py(i%5?372:381),color)
 }
 lcd.fillStyle=displayTint;lcd.textAlign='center';lcd.font='17px monospace'
 lcd.fillText('-40  -20  -10  -5   0   +5',x,25);lcd.fillText('VU',x,85)
 const a=(amp-.52)*.78
 line(lcd,x+Math.sin(a)*319,410-Math.cos(a)*319,x+Math.sin(a)*377,410-Math.cos(a)*377,displayTint,5)
}
function meter(i){
 if(!playing)return 0
 channels[i].getFloatTimeDomainData(rmsData)
 let sum=0
 for(const x of rmsData)sum+=x*x
 return Math.max(0,Math.min(1,(10*Math.log10(sum/rmsData.length)+44)/40))
}
let last=-100
function frame(now){
 requestAnimationFrame(frame)
 if(now-last<(reduce.matches&&!playing?300:32))return
 last=now
 const t=reduce.matches?0:now/1000
 if(analyser){analyser.getByteFrequencyData(data);analyser.getByteTimeDomainData(signal)}
 const energy=i=>playing?data[i]/255:.38+.19*Math.sin(t*2+i)
 const w=Math.floor(innerWidth)
 if(wave.canvas.width!==w){wave.canvas.width=w;wave.canvas.height=400}
 wave.clearRect(0,0,w,400)
 for(let i=0;i<w;i+=6){
  let x=i/w,amp=(.49+.22*Math.sin(43*x+t)+.2*Math.sin(74*x-t*1.3)+.08*Math.cos(231*x+t))*140*(.78+energy(i%55))
  for(let j=0;j<amp;j+=5){
   wave.fillStyle='hsla('+waveHue+',92%,60%,'+((1-j/amp)*.85)+')'
   wave.fillRect(i,200+j,3,3);wave.fillRect(i,200-j,3,3)
  }
 }
 bars.clearRect(0,0,400,116)
 lcd.fillStyle='#030d18';lcd.fillRect(0,0,720,178)
 for(let i=0;i<42;i++){
  const a=energy(i*2)
  bars.fillStyle=displayTint;bars.fillRect(i*9.6,110-a*100,6,a*100)
  if(mode===1){lcd.fillStyle=displayTint;lcd.fillRect(19+i*16,90-a*84,12,3+a*84)}
 }
 if(!mode){vu(178,meter(0));vu(538,meter(1))}
 if(mode===2){
  let y=50
  for(let i=0;i<680;i++){
   const next=playing?50+(signal[i]-128)*.32:50+20*Math.sin(i*.11+t)*Math.sin(i*.03)
   line(lcd,20+i,y,21+i,next,displayTint);y=next
  }
 }
 lcd.fillStyle=displayTint;lcd.textAlign='left';lcd.font='bold 23px monospace'
 lcd.fillText((now<until?notice:playing?'PLAY  /  '+modes[mode]:'DEMO  /  '+modes[mode]).toUpperCase(),20,116,680)
 lcd.fillText(tracks[track].toUpperCase().slice(0,46),20,142,680)
 const sec=Math.floor(position())
 lcd.fillText(String(Math.floor(sec/60)).padStart(2,'0')+':'+String(sec%60).padStart(2,'0')+'   /   VOL '+(muted?'MUTE':volume)+'   /   '+(loop?'RPT':'ONCE'),20,169)
}
requestAnimationFrame(frame)
for(const y of [22,32,54,70,59,44,49,35,19,26])$('eq').innerHTML+='<b style="--y:'+y+'%"></b>'
const gallery=[
  ['Red 218','red-218','red-218'],
  ['Silver VU','silver-vu','silver-vu'],
  ['Blue OEL','blue-oel','blue-oel'],
  ['CD DSP','cd-dsp','cd-dsp'],
  ['MDA-7755J','mda-7755j','mda-7755j'],
  ['Twin Pulse','twin-pulse','twin-pulse'],
  ['JDM Arc','jdm-arc','jdm-arc'],
  ['Triple Dial','triple-dial','triple-dial'],
  ['CarPlay','carplay','carplay'],
  ['Android Auto','android-auto','android-auto'],
  ['Amber Tape','amber','Amber'],
  ['Night Drive','night','Night'],
  ['Prism DSP','prism','Prism'],
  ['Touring LCD','touring','Touring'],
  ['Studio 11','studio','Studio'],
  ['Studio BBE','studiobbe','StudioBBE'],
  ['Pacific','pacific','Pacific'],
  ['Aurum','aurum','Aurum'],
  ['Crystal','crystal','Crystal'],
  ['Monza','monza','Monza'],
  ['Cobalt','cobalt','Cobalt'],
  ['Ember','ember','Ember'],
  ['Reference','reference','Reference'],
  ['C90 Cassette','cassette','Cassette']
]
let current=0
function show(i){
 current=(i+gallery.length)%gallery.length
 const [name,slug,original]=gallery[current]
 const stage=$('stage')
 const pic=new Image()
 pic.id='preview'
 pic.alt=name
 pic.decoding='async'
 pic.fetchPriority='high'
 stage.textContent='Loading '+name+'…'
 stage.setAttribute('aria-busy','true')
 stage.append(pic)
 pic.hidden=true
 let timer
 const url='decks/'+slug+'.webp'
 function request(src){
  clearTimeout(timer)
  timer=setTimeout(()=>{if(pic.parentNode===stage && pic.hidden)pic.onerror()},5500)
  pic.src=src
 }
 pic.onload=()=>{
  clearTimeout(timer)
  if(pic.parentNode!==stage)return
  stage.replaceChildren(pic)
  stage.setAttribute('aria-busy','false')
  pic.hidden=false
  if(!reduce.matches)pic.animate([{opacity:.3,transform:'translateY(8px)'},{opacity:1,transform:'none'}],{duration:230})
 }
 let tries=0
 pic.onerror=()=>{
  clearTimeout(timer)
  if(pic.parentNode!==stage || !pic.hidden)return
  if(++tries===1)return request(url+'?retry=1')
  if(tries===2)return request('docs/screenshots/'+original+'.png')
  {
   if(pic.parentNode!==stage)return
   stage.setAttribute('aria-busy','false')
   const retry=document.createElement('button')
   retry.textContent='Retry '+name+' preview'
   retry.onclick=()=>show(current)
   stage.replaceChildren(retry)
  }
 }
 request(url)
 $('model').textContent=name+'  ·  '+(current+1)+' / '+gallery.length
 Array.from($('picks').children).forEach((b,j)=>{
  b.classList.toggle('active',j===current)
  b.setAttribute('aria-pressed',String(j===current))
 })
}
gallery.forEach(([name,slug,original],i)=>{
 const b=document.createElement('button')
 const thumb=new Image()
 thumb.alt=''
 thumb.fetchPriority='low'
 thumb.onerror=()=>{thumb.onerror=null;thumb.src='docs/screenshots/'+original+'.png'}
 thumb.src='decks/'+slug+'.webp'
 b.append(thumb,name)
 b.onclick=()=>show(i)
 $('picks').append(b)
})
$('back').onclick=()=>show(current-1);$('forward').onclick=()=>show(current+1);show(0)

if(!reduce.matches){
 const reveal=new IntersectionObserver(entries=>{
  for(const entry of entries)if(entry.isIntersecting){
   entry.target.animate([{opacity:0,transform:'translateY(32px)'},{opacity:1,transform:'translateY(0)'}],{duration:730,easing:'ease-out'})
   reveal.unobserve(entry.target)
  }
 })
 document.querySelectorAll('article,.block h2,.gallery,#download .actions').forEach(el=>reveal.observe(el))
}

