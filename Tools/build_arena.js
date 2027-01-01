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
function ring(lo,hi,y,col,count=96,test=()=>true){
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
for(const radius of [23,44])ring(radius,radius+1,.014,i=>i%2?white:red)
for(const radius of [29,36])ring(radius,radius+.12,.018,white,96,i=>i%2)
for(let i=0;i<48;i++){
 const a=i*Math.PI/24
 const seat=(r,y,w,h,d,c)=>box(r*Math.cos(a),y,r*Math.sin(a),w,h,d,c,a)
 seat(22,1,1,2,3,i%2?ink:gold)
 if(i<2||i>46)continue
 seat(45,1,.6,2,6,i%2?ink:gold)
 for(let j=0;j<4;j++){
 seat(46+j*1.6, .6+j*.4,1.7,1.2+j*.8,7,j%2?ink:red)
 seat(46+j*1.6,1.65+j*.8,1,.8,4,i%3?white:gold)
 }
 if(i%3===0){seat(52,5,1,10,1,ink);seat(49,10,9,.5,20,red)}
}
for(let j=0;j<22;j++)for(let k=0;k<2;k++)box(23.5+j,.026,k,1,.02,1,(j+k)%2?white:ink)
save('raceBowl')
for(const x of [-1.6,1.6])box(x,.04,0,.14,.035,5,mint)
box(0,.04,-2.5,3.3,.04,.16,mint)
for(const x of [-.5,.5])box(x,.05,.4,.27,.04,1.6,mint,x)
save('raceBox')
ring(0,1,.045,0x633f32,21);ring(.7,.82,.05,0xbc8660,21,i=>i%4===0)
save('raceMud')
for(const [id,col] of Object.entries({raceGold:gold,raceRed:red,raceMint:mint,raceDark:ink,raceWhite:white,raceBrown:0x754630})) {box(0,0,0,1,1,1,col);save(id)}
const header=Buffer.alloc(4);header.writeInt32LE(models.length)
fs.writeFileSync('Unity/Assets/Resources/ArenaModels.bytes',Buffer.concat([header,...models]))
