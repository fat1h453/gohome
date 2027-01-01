// node Tools/build_arena.js — indexed meshes in the game's vertex colour format
const fs=require('fs'), models=[]
let points=[],faces=[]
const ink=0x20304a,gold=0xffbb39,red=0xde4252,mint=0x40f3bc,white=0xfff3cf
function quad(a,b,c,d,col){
 const n=points.length
 for(const p of [a,b,c,d]) points.push([...p,col])
 faces.push(n,n+1,n+2,n,n+2,n+3,n+2,n+1,n,n+3,n+2,n)
}
function box(x,y,z,w,h,d,col,turn=0){
 const p=(a,b,c)=>[x+(a*w*Math.cos(turn)-c*d*Math.sin(turn))/2,y+b*h/2,z+(a*w*Math.sin(turn)+c*d*Math.cos(turn))/2]
 for(const s of [-1,1]){
 quad(p(-1,s,-1),p(1,s,-1),p(1,s,1),p(-1,s,1),col)
 quad(p(-1,-1,s),p(1,-1,s),p(1,1,s),p(-1,1,s),col)
 quad(p(s,-1,-1),p(s,-1,1),p(s,1,1),p(s,1,-1),col)
 }
}
// Soft enamel edges, rounded kerbs and sculpted symbols.
function oval(x,y,z,a,h,b,col,n=48){
 for(let j=0;j<12;j++){
  const t=-Math.PI/2+j*Math.PI/12
  const p=(i,t)=>[x+a*Math.cos(t)*Math.cos(i*2*Math.PI/n),y+h*Math.sin(t),z+b*Math.cos(t)*Math.sin(i*2*Math.PI/n)]
  for(let i=0;i<n;i++)quad(p(i,t),p(i+1,t),p(i+1,t+Math.PI/12),p(i,t+Math.PI/12),col)
 }
}
function enamel(x,y,z,w,h,d,col,turn=0){
 const radius=Math.min(.18,w*.24,h*.24,d*.24)
 const levels=[]
 for(let s of [-1,1]) for(let i=0;i<=4;i++){
  const t=(i/4+(s-1)/2)*Math.PI/2
  levels.push([s*(h/2-radius)+radius*Math.sin(t),radius*Math.cos(t)])
 }
 function row([v,r]){
  const list=[]
  for(let j=0;j<4;j++)for(let i=0;i<=5;i++){
   const t=(j+i/5)*Math.PI/2
   const a=(j===0||j===3?1:-1)*(w/2-radius)+r*Math.cos(t)
   const c=(j<2?1:-1)*(d/2-radius)+r*Math.sin(t)
   list.push([x+a*Math.cos(turn)-c*Math.sin(turn),y+v,z+a*Math.sin(turn)+c*Math.cos(turn)])
  }
  return list
 }
 let last
 for(const level of levels){
  const next=row(level)
  if(last)for(let i=0;i<24;i++)quad(last[i],last[(i+1)%24],next[(i+1)%24],next[i],col)
  last=next
 }
 for(const level of [levels[0],levels[9]]){
  const p=row(level);quad(p[0],p[6],p[12],p[18],col)
 }
}
function ring(lo,hi,y,col,count=384,test=()=>true){
 const p=(i,r)=>[r*Math.cos(i*2*Math.PI/count),y,r*Math.sin(i*2*Math.PI/count)]
 for(let i=0;i<count;i++)if(test(i))quad(p(i,lo),p(i,hi),p(i+1,hi),p(i+1,lo),typeof col==='function'?col(i):col)
}
function save(name){
 const data=Buffer.alloc(24+points.length*16+faces.length*4)
 data.write(name);data.writeInt32LE(points.length,16);data.writeInt32LE(faces.length,20)
 let pos=24
 for(const [x,y,z,c] of points){
 for(const f of [x,y,z])pos=data.writeFloatLE(f,pos)
 pos=data.writeUInt32BE(c*256+255,pos)
 }
 for(const i of faces)pos=data.writeInt32LE(i,pos)
 models.push(data);points=[];faces=[]
}
ring(0,46,-.05,0x596c74)
ring(23,45,0,0x404963)
for(const radius of [23,44])ring(radius,radius+1,.014,i=>i%8<4?white:red)
for(const radius of [29,36])ring(radius,radius+.12,.018,white,96,i=>i%2)
for(let i=0;i<96;i++){
 const a=i*Math.PI/48
 const seat=(r,y,w,h,d,c)=>box(r*Math.cos(a),y,r*Math.sin(a),w,h,d,c,a)
 seat(22,1,1,2,1.52,i%4<2?ink:gold)
 if(i<3||i>93)continue
 seat(45,1,.6,2,3,i%4<2?ink:gold)
}
// Stepped grandstands, curving fascia and cantilevered roof above the home stands.
const polar=(i,r,h)=>[r*Math.cos(i*Math.PI/96),h,r*Math.sin(i*Math.PI/96)]
for(let i=5;i<187;i++){
 const strip=(a,b,c,d,col)=>quad(polar(i,a,b),polar(i+1,a,b),polar(i+1,c,d),polar(i,c,d),col)
 for(let row=0;row<5;row++){
  const r=45.4+row*2.35,y=2.2+row*3.1
  strip(r,y,r+2.35,y,0x405472)
  strip(r,y-.46,r,y,row%2?0x9a394e:ink)
  strip(r,y-.16,r,y-.07,row%2?gold:mint)
  strip(r,y-.46,r+2.35,y-.46,ink)
  if(i==5||i==186){
   const j=i==5?i:i+1
   quad(polar(j,r,y),polar(j,r+2.35,y),polar(j,r+2.35,y-.46),polar(j,r,y-.46),gold)
  }
 }
 strip(57.15,0,57.15,16,i%6?ink:0x355774)
 strip(57.15,16,57.15,16.35,gold)
 const angle=(i+.5)*Math.PI/96
 const post=(r,y,w,h,d,c)=>box(r*Math.cos(angle),y,r*Math.sin(angle),w,h,d,c,angle)
 if(i%4===0)post(53.75,7.3,.36,14.6,.38,ink)
 if(i<38||i>153){
  strip(57.2,16.35,57.2,17,red)
 }else{
  strip(57.2,19,44,21,i%12<6?0xa63351:0xc34252)
  strip(44,21,44,20.45,ink)
  strip(44,20.45,44,20.3,gold)
  if(i%6===0)post(56.7,17,.4,4.4,.4,gold)
 }
 if([18,44,80,112,148,174].includes(i)){
  post(56,20,.43,11,.42,ink)
  post(56,26,.55,2.7,6.6,ink)
  for(let k=0;k<6;k++)for(let j=0;j<2;j++){
   const p=polar(i+.5,55.66,25.45+j*1.1), u=k-2.5
   box(p[0]-u*Math.sin(angle),p[1],p[2]+u*Math.cos(angle),.25,.78,.8,white,angle)
  }
 }
}
// Infield with chalk baselines and four bases.
ring(0,21.5,.015,i=>i%32<16?0x478566:0x518f69)
ring(13.9,17,.025,0xb9784d)
for(let i=0;i<4;i++){
 const a=i*Math.PI/2,b=a+Math.PI/4
 box(15*Math.cos(a),.08,15*Math.sin(a),1.1,.09,1.1,white,b)
 box(10.6066*Math.cos(b),.045,10.6066*Math.sin(b),.14,.026,21.2,white,b)
}
ring(0,3,.04,0xc48557)
for(let j=0;j<22;j++)for(let k=0;k<2;k++)box(23.5+j,.026,k,1,.02,1,(j+k)%2?white:ink)
save('raceBowl')
for(const x of [-1.6,1.6])box(x,.04,0,.14,.035,5,mint)
box(0,.04,-2.5,3.3,.04,.16,mint)
for(const x of [-.5,.5])box(x,.05,.4,.27,.04,1.6,mint,x)
save('raceBox')
ring(0,1,.045,0x633f32,96);ring(.7,.82,.05,0xbc8660,64,i=>i%4===0)
save('raceMud')
for(const [id,col] of Object.entries({raceGold:gold,raceRed:red,raceMint:mint,raceDark:ink,raceWhite:white,raceBrown:0x754630})) {enamel(0,0,0,1,1,1,col);save(id)}
for(let i=0;i<96;i++){
 const p=(j,off)=>{let t=j*Math.PI/48;return [.035*16*Math.sin(t)**3,.035*(13*Math.cos(t)-5*Math.cos(2*t)-2*Math.cos(3*t)-Math.cos(4*t)),off]}
 for(let s of [-1,1])quad([0,0,s*.19],p(i,0),p(i+1,0),[0,0,s*.19],0xff637f)
}
save('vipHeart')
for(let i=0;i<120;i++){
 const p=(j,h,r)=>[r*Math.cos(j*Math.PI/60),h,r*Math.sin(j*Math.PI/60)]
 const high=j=>.29+.32*Math.pow((1+Math.cos(j*Math.PI/10))*.5,3)
 quad(p(i,0,.47),p(i+1,0,.47),p(i+1,high(i+1),.59),p(i,high(i),.59),gold)
 quad(p(i,.05,.51),p(i+1,.05,.51),p(i+1,.14,.53),p(i,.14,.53),0xffe6a3)
 if(i%20===0)oval(...p(i,.57,.59),.075,.075,.075,mint,16)
}
save('vipCrown')
oval(0,0,0,.5,.5,.5,0xffdb94)
save('vipLamp')
const header=Buffer.alloc(4);header.writeInt32LE(models.length)
fs.writeFileSync('Unity/Assets/Resources/ArenaModels.bytes',Buffer.concat([header,...models]))
