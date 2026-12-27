// The wolf's hill (Pigle #170), drawn in code on a canvas. wolf_hill.py runs it in a browser and saves what it draws.
// From the approved moving sketch (right-side-01, direction C). The wolf: grey fur like his wolfbots, their dark visor with amber lights, a patched
// work coat and the mechanical remote. Each part is drawn about the point it turns on; PARTS says where the game cuts it (WolfParts.cs).
const INK='#2a2233',FUR=['#98a4bd','#727d9b','#c9d2e2'],COAT=['#2f7476','#215459','#43948f'],AMB='#ffb84a';
function shape(c,fill,f,lw=7){c.beginPath();f(c);c.fillStyle=fill;c.fill();if(lw){c.lineWidth=lw;c.lineJoin=c.lineCap='round';c.strokeStyle=INK;c.stroke();}}
const poly=(c,col,p,lw=7)=>shape(c,col,c=>{p.forEach(q=>c.lineTo(q[0],q[1]));c.closePath();},lw),facet=(c,col,p)=>poly(c,col,p,0);
function canvas(w,h){const e=document.createElement('canvas');e.width=w;e.height=h;return e;}

const remote=on=>c=>{c.lineCap='round';for(const[w,s]of[[11,INK],[4,'#cfd6e2']]){c.beginPath();c.moveTo(-12,-40);c.lineTo(-22,-98);c.lineWidth=w;c.strokeStyle=s;c.stroke();}
 if(on){c.shadowColor='#7ff0e2';c.shadowBlur=22;}shape(c,on?'#c8fff6':'#d8584a',c=>c.arc(-23,-104,on?12:9,0,7),6);c.shadowBlur=0;
 shape(c,'#a8763f',c=>c.roundRect(-30,-42,58,82,10));facet(c,'#c08d4f',[[-26,-38],[6,-38],[-26,16]]);shape(c,on?'#7ff0e2':'#3a8f8c',c=>c.roundRect(-20,-32,38,20,4),5);
 shape(c,'#e9dfcc',c=>c.arc(-9,8,11,0,7),5);shape(c,INK,c=>c.arc(-9,8,3.5,0,7),0);shape(c,'#e2533f',c=>c.arc(15,0,6,0,7),4);shape(c,'#f2b541',c=>c.arc(14,20,6,0,7),4);};

// x, y: the point it turns on, in the drawing below. at: where that point is on the wolf at rest, for the moon's light on his back.
const PARTS={
 RemoteOff:{x:0,y:0,draw:remote(false)},RemoteOn:{x:0,y:0,draw:remote(true)},
 Coat:{x:0,y:-40,at:0,draw(c){poly(c,COAT[0],[[-40,-196],[34,-198],[64,-130],[76,-40],[52,-48],[30,-34],[4,-46],[-22,-34],[-44,-46],[-62,-36],[-62,-110]]);
  facet(c,COAT[1],[[34,-194],[60,-128],[71,-46],[52,-52],[30,-39],[14,-120]]);facet(c,COAT[2],[[-38,-192],[-8,-192],[-32,-52],[-44,-51],[-58,-44],[-58,-108]]);
  poly(c,'#b98544',[[22,-104],[50,-98],[46,-70],[18,-76]],5);c.strokeStyle='#f0e4d0';c.lineWidth=3;c.beginPath();for(const[x,y]of[[27,-98],[39,-95],[24,-82],[37,-79]]){c.moveTo(x,y);c.lineTo(x+4,y+6);}c.stroke();
  for(const y of[-150,-116,-82])shape(c,'#f0e4d0',c=>c.arc(-26-(y+150)*.05,y,5,0,7),4);}},
 Wave:{x:0,y:0,draw(c){c.strokeStyle='#7ff0e2';c.lineWidth=7;c.lineCap='round';c.beginPath();c.arc(0,0,100,Math.PI*.76,Math.PI*1.24);c.stroke();}},
 Head:{x:0,y:0,at:-4,draw(c){poly(c,FUR[0],[[-40,-34],[-6,-60],[40,-50],[62,-14],[76,8],[56,12],[66,34],[42,32],[40,54],[16,40],[-8,46],[-30,24],[-40,0]]);
  facet(c,FUR[1],[[38,-46],[58,-13],[68,6],[50,8],[58,28],[38,27],[36,44],[18,34],[24,-6]]);facet(c,'#b4bed2',[[-36,-31],[-6,-55],[22,-50],[-4,-28]]);
  poly(c,FUR[2],[[-34,-14],[-98,-2],[-122,8],[-114,22],[-60,27],[-22,26]]);facet(c,'#a9b4ca',[[-116,19],[-60,24],[-24,23],[-34,8]]);
  shape(c,INK,c=>c.ellipse(-118,4,13,10,-.25,0,7),0);shape(c,'#8f8aa8',c=>c.ellipse(-121,1,4,2.5,-.3,0,7),0);
  c.strokeStyle=INK;c.lineWidth=17;c.beginPath();c.moveTo(-8,-24);c.lineTo(58,-14);c.stroke();c.strokeStyle='#8a5a3c';c.lineWidth=8;c.stroke();
  shape(c,'#6d7691',c=>c.roundRect(-55,-43,67,38,18));shape(c,'#221a2d',c=>c.roundRect(-49,-37,55,26,13),0);}},
 Jaw:{x:-24,y:24,draw(c){poly(c,FUR[1],[[-22,14],[-92,24],[-88,37],[-54,46],[-8,46]]);facet(c,'#b5434f',[[-26,20],[-84,28],[-60,36],[-26,38]]);}},
 Limb:{x:0,y:0,draw(c){c.fillStyle='#fff';c.beginPath();c.roundRect(-42,-21,84,42,21);c.fill();}},
 EarFront:{x:30,y:-46,at:30,draw(c){poly(c,FUR[0],[[4,-46],[38,-124],[54,-34]]);facet(c,FUR[1],[[38,-114],[50,-39],[34,-44]]);poly(c,'#7fb0b4',[[24,-92],[38,-124],[45,-86],[35,-81]],5);
  for(const[x,y]of[[33,-92],[38,-104]])shape(c,INK,c=>c.arc(x,y,2.6,0,7),0);}},
 Leg:{x:0,y:-62,at:0,draw(c){poly(c,FUR[1],[[-15,-62],[17,-62],[13,-14],[-13,-14]]);poly(c,'#4a3a4e',[[-38,0],[-34,-17],[-12,-26],[17,-24],[18,0]]);facet(c,'#63506a',[[-31,-15],[-12,-23],[-8,-12]]);}},
 Tail:{x:44,y:-70,at:44,draw(c){poly(c,FUR[1],[[38,-88],[82,-82],[118,-104],[134,-150],[164,-118],[160,-76],[126,-44],[80,-36],[40,-50]]);facet(c,FUR[0],[[46,-80],[84,-76],[122,-98],[136,-140],[140,-92],[96,-58]]);
  poly(c,FUR[2],[[134,-150],[164,-118],[162,-92],[148,-104],[142,-92],[134,-112],[120,-106]]);}},
 Collar:{x:0,y:-40,at:0,draw(c){poly(c,FUR[2],[[-58,-190],[-50,-214],[40,-218],[62,-190],[46,-184],[44,-164],[26,-176],[12,-154],[-4,-174],[-20,-154],[-30,-174],[-50,-166],[-46,-184]]);
  facet(c,'#a9b4ca',[[4,-212],[38,-214],[56,-191],[42,-188],[40,-172],[25,-184],[12,-166]]);}},
 Mouth:{x:-22,y:18,draw(c){facet(c,'#3b1a2c',[[-22,18],[-96,24],[-81.7,60.4],[-16,34]]);}},
 EarBack:{x:-14,y:-46,at:-14,draw(c){poly(c,FUR[1],[[-30,-40],[-26,-112],[2,-50]]);facet(c,'#4b4664',[[-21,-52],[-20,-92],[-6,-54]]);}},
 Hand:{x:0,y:0,draw(c){shape(c,'#5b4458',c=>c.arc(0,0,17,0,7));}},
 Eye:{x:0,y:0,draw(c){c.shadowColor=AMB;c.shadowBlur=10;shape(c,AMB,c=>c.ellipse(0,0,8,13,0,0,7),0);}},
 Brow:{x:-21,y:-37,draw(c){c.beginPath();c.roundRect(-49,-37,55,26,13);c.clip();facet(c,'#221a2d',[[-52,-40],[10,-40],[10,-35],[-22,-19],[-52,-35]]);}},
 Teeth:{x:-60,y:26,draw(c){for(let i=0;i<4;i++)poly(c,'#f3eee2',[[-90+i*17,20],[-79+i*17,20],[-85+i*17,33]],3);}},
};
// boxes: name → [sheetX, sheetY, width, height, left, top], out of WolfParts.cs
function wolf(boxes,k,w,h){const e=canvas(w,h),c=e.getContext('2d'),clipped=[];
 for(const n in boxes){const[sx,sy,bw,bh,l,t]=boxes[n],P=PARTS[n],o=canvas(Math.round(bw*k),Math.round(bh*k)),q=o.getContext('2d');q.scale(k,k);q.translate(-l-P.x,-t-P.y);q.save();P.draw(q);q.restore();
  if(P.at!==undefined){q.globalCompositeOperation='source-atop';const d=P.at-P.x,g=q.createLinearGradient(-120-d,0,168-d,0);g.addColorStop(0,'rgba(255,240,205,0)');g.addColorStop(1,'rgba(255,240,205,.3)');q.fillStyle=g;q.fillRect(-300,-300,700,700);}
  // nothing may touch its box's edge: it would be cut, or show in the part beside it
  const d=o.getContext('2d').getImageData(0,0,o.width,o.height).data,W=o.width,H=o.height;let worst=0;for(let i=0;i<W;i++)worst=Math.max(worst,d[i*4+3],d[((H-1)*W+i)*4+3]);for(let j=0;j<H;j++)worst=Math.max(worst,d[j*W*4+3],d[(j*W+W-1)*4+3]);if(worst>16)clipped.push(n+' '+worst);
  c.drawImage(o,Math.round(sx*k),Math.round(sy*k));}
 return[e.toDataURL(),clipped];}

// ---- the land: points on the 1920x1080 picture. The numbers are HillLayout's ----
const LAND={wide:519,tall:312,left:5,right:60,top:24,bottom:40};
const OUT=[[519,278],[455,193],[394,53],[322,7],[192,0],[96,10],[0,43]],WAY=[[139,41],[192,156],[324,96],[507,293]];
function hill(k){const{wide,tall,left,right,top,bottom}=LAND,W=left+wide+right,H=top+tall+bottom,e=canvas(W*k,H*k),c=e.getContext('2d');c.scale(k,k);c.translate(left+wide,top);
 const P=OUT.map(([x,y])=>[-x,y]),low=tall+bottom,[f,m,s,a,b,d,z]=P,end=[right,z[1]+22];
 facet(c,'#37335c',[f,m,s,a,b,d,z,end,[right,low],[-wide,low]]);
 facet(c,'#443f6d',[a,b,[-240,110],[-354,low],[-444,low],s]);facet(c,'#2f2b50',[d,z,end,[right,low],[-110,low],[-149,132]]);facet(c,'#3e3965',[b,d,[-149,132],[-240,110]]);facet(c,'#322e55',[f,m,s,[-444,low],[-wide,low]]);
 // the way down, wider as it comes nearer
 const at=t=>{const u=1-t;return[0,1].map(i=>u*u*u*WAY[0][i]*(i?1:-1)+3*u*u*t*WAY[1][i]*(i?1:-1)+3*u*t*t*WAY[2][i]*(i?1:-1)+t*t*t*WAY[3][i]*(i?1:-1));};
 for(const[o,col]of[[6,'#2b2749'],[0,'#5d5583']]){const L=[],R=[];for(let i=0;i<=40;i++){const t=i/40,p=at(t),q=at(Math.min(1,t+.01)),r=at(Math.max(0,t-.01)),n=Math.hypot(q[0]-r[0],q[1]-r[1])||1,w=5+t*t*44+o,nx=-(q[1]-r[1])/n*w,ny=(q[0]-r[0])/n*w;L.push([p[0]+nx,p[1]+ny]);R.unshift([p[0]-nx,p[1]-ny]);}facet(c,col,[...L,...R]);}
 c.strokeStyle='#8783b8';c.lineWidth=3.6;c.lineJoin=c.lineCap='round';c.beginPath();for(const q of[f,m,s,a,b,d,z,end])c.lineTo(q[0],q[1]);c.stroke();
 for(const[x,y,g]of[[-338,18,11],[-150,6,13],[-32,34,11]])facet(c,'#59548a',[[x-g,y+4],[x-g*.7,y-g],[x-1,y],[x+2,y-g*1.4],[x+g*.6,y],[x+g*1.2,y-g*.7],[x+g,y+4]]);
 // the barn's shadow on it
 c.globalCompositeOperation='source-atop';const g=c.createLinearGradient(-wide,0,-wide+150,0);g.addColorStop(0,'rgba(16,10,30,.5)');g.addColorStop(1,'rgba(16,10,30,0)');c.fillStyle=g;c.fillRect(-wide-left,-top,160,H);
 return e.toDataURL();}
function pine(c,x,y,h){facet(c,'#1c1a33',[[x,y-h],[x-h*.27,y],[x+h*.27,y]]);facet(c,'#2c2b4c',[[x,y-h],[x+h*.27,y],[x+h*.03,y]]);}
// the low land behind everything; 0 = the horizon, the picture's own left edge at 40
function far(k){const e=canvas(2000*k,280*k),c=e.getContext('2d');c.scale(k,k);c.translate(40,84);c.scale(1.2,1.2);
 facet(c,'#26223f',[[-40,-12],[0,4],[130,-34],[300,-8],[470,-52],[640,-6],[1100,-10],[1230,-46],[1420,-18],[1600,-60],[1640,-52],[1640,170],[-40,170]]);
 facet(c,'#2d2949',[[470,-52],[640,-6],[560,170],[430,170]]);facet(c,'#2d2949',[[130,-34],[300,-8],[260,170],[90,170]]);
 for(const[x,h]of[[392,30],[410,42],[432,34],[520,26],[536,36]])pine(c,x,-14,h);
 facet(c,'#322d50',[[-40,40],[0,34],[210,26],[420,44],[872,58],[1640,58],[1640,170],[-40,170]]);facet(c,'#3a345b',[[210,26],[420,44],[470,170],[330,170]]);
 // a fence from the board to the barn; the barn covers its end
 c.strokeStyle='#221e38';c.lineWidth=5;c.beginPath();for(const o of[-24,-10]){c.moveTo(384,50+o);c.lineTo(860,66+o);}for(let x=400;x<856;x+=44){const q=50+(x-384)/476*16;c.moveTo(x,q+4);c.lineTo(x,q-34);}c.stroke();
 return e.toDataURL();}
function cloud(k){const e=canvas(288*k,64*k),c=e.getContext('2d');c.scale(k,k);c.translate(144,44);c.fillStyle='#3a3358';c.beginPath();for(const q of[[-.5,0],[-.36,-13],[-.12,-17],[.02,-31],[.2,-25],[.31,-11],[.5,0],[.28,9],[-.3,8]])c.lineTo(q[0]*276,q[1]*1.2);c.fill();return e.toDataURL();}

// ---- the wolf's robotic tree, from the approved sketch (#164, trees-06), drawn plain: at its real size a head is 60 points wide ----
// Units: 0, 0 = its foot. The arms, the gears and the lamps are pictures of their own, so they can move and light up; HillPlaces says where.
const STEEL=['#2f3549','#4d5570','#727c98','#a9b5ca'],RUST=['#4a2b30','#8a4c38','#b56c42','#e09c5c'],BRASS=['#4c3a30','#8a6433','#c2923d','#edc566'];
function tube(c,P,w,pal,lw=6){c.lineJoin=c.lineCap='round';const l=(dx,dy,W,s)=>{c.beginPath();for(const q of P)c.lineTo(q[0]+dx,q[1]+dy);c.lineWidth=W;c.strokeStyle=s;c.stroke();};l(0,0,w+lw*2,INK);l(0,0,w,pal[1]);l(-w*.16,-w*.16,w*.5,pal[2]);l(-w*.24,-w*.24,w*.2,pal[3]);}
const bolt=(c,x,y,r=2.2)=>shape(c,INK,c=>c.arc(x,y,r,0,7),0);
function tree(k){const e=canvas(136*k,336*k),c=e.getContext('2d');c.scale(k,k);c.translate(68,316);
 const wx=y=>41+(23-41)*(-y/186),bay=(y,h)=>{const a=wx(y)-4,b=wx(y-h)-4;poly(c,'#1d1830',[[-a,y],[-b,y-h],[b,y-h],[a,y]],0);};
 bay(-6,176);
 tube(c,[[-wx(-10)+4,-10],[wx(-80)-4,-78]],5,BRASS,4);tube(c,[[wx(-10)-4,-10],[-wx(-80)+4,-78]],5,STEEL,4);           // the braces, behind who hangs there
 for(const q of[-1,1])tube(c,[[q*41,-2],[q*23,-188]],9,q<0?RUST:STEEL);
 for(const y of[-83,-160])tube(c,[[-wx(y)-3,y],[wx(y)+3,y]],7,y<-100?RUST:STEEL,5);
 for(const q of[-1,1]){poly(c,q<0?STEEL[1]:RUST[1],[[q*41-17,8],[q*41-13,-9],[q*41+13,-9],[q*41+17,8]],6);facet(c,q<0?STEEL[2]:RUST[2],[[q*41-12,-6],[q*41+8,-6],[q*41+2,-1],[q*41-13,-1]]);}
 // patches on the legs
 for(const[q,y,pal]of[[-1,-56,STEEL],[1,-122,RUST],[1,-34,BRASS]]){const x=q*wx(y);poly(c,pal[1],[[x-11,y-9],[x+10,y-11],[x+11,y+9],[x-10,y+10]],5);facet(c,pal[2],[[x-8,y-6],[x+8,y-8],[x+4,y+1],[x-8,y+2]]);bolt(c,x-5,y+5);bolt(c,x+5,y+4);}
 // the shoulders and the neck
 poly(c,STEEL[1],[[-34,-162],[34,-162],[25,-192],[-25,-192]],6);facet(c,STEEL[2],[[-30,-165],[4,-165],[-4,-189],[-23,-189]]);facet(c,STEEL[0],[[30,-165],[18,-165],[14,-189],[23,-189]]);
 // his head: the wolf's own mask, in scrap. One copper ear
 c.save();c.translate(0,-226);c.scale(.335,.335);const S=STEEL,H=[[-112,-84],[-100,-206],[-38,-122],[38,-122],[100,-206],[112,-84],[100,6],[50,62],[28,112],[-28,112],[-50,62],[-100,6]];
 poly(c,S[1],H,36);facet(c,RUST[2],[[-112,-84],[-100,-206],[-38,-122]]);facet(c,RUST[3],[[-112,-84],[-100,-206],[-86,-104]]);facet(c,S[2],[[112,-84],[100,-206],[38,-122]]);facet(c,S[0],[[90,-168],[88,-104],[56,-120]]);facet(c,RUST[0],[[-86,-168],[-88,-104],[-56,-120]]);
 facet(c,S[3],[[-38,-122],[38,-122],[20,-14],[-20,-14]]);facet(c,S[2],[[-112,-84],[-38,-122],[-20,-14],[-100,6]]);facet(c,S[2],[[-100,6],[-20,-14],[-50,62]]);facet(c,S[0],[[100,6],[20,-14],[50,62]]);
 facet(c,S[2],[[-50,62],[-20,-14],[20,-14],[50,62],[28,112],[-28,112]]);facet(c,S[3],[[-50,62],[-20,-14],[0,-14],[0,112],[-28,112]]);
 facet(c,INK,[[-26,44],[26,44],[12,70],[-12,70]]);c.strokeStyle=INK;c.lineWidth=9;c.lineJoin='round';c.beginPath();for(const q of[[-34,94],[-17,84],[0,94],[17,84],[34,94]])c.lineTo(q[0],q[1]);c.stroke();
 for(const q of[-1,1]){shape(c,'#1d1830',c=>c.arc(q*55,-38,40,0,7),0);c.lineWidth=24;c.lineCap='round';c.strokeStyle=INK;c.beginPath();c.moveTo(q*98,-92);c.lineTo(q*20,-66);c.stroke();}
 c.restore();
 for(const q of[-1,1]){c.lineCap='round';for(const[w,s]of[[8,INK],[3,STEEL[2]]]){c.beginPath();c.moveTo(q*27,-276);c.lineTo(q*36,-299);c.lineWidth=w;c.strokeStyle=s;c.stroke();}}      // the ears end in lamps
 moonlit(c);return e.toDataURL();}
// The moon's light from above, on what is drawn already
function moonlit(c){c.globalCompositeOperation='source-atop';const g=c.createLinearGradient(-40,-300,30,0);g.addColorStop(0,'rgba(255,240,205,.07)');g.addColorStop(1,'rgba(22,16,44,.2)');c.fillStyle=g;c.fillRect(-200,-400,400,500);}
// An arm: from its shoulder at 0, 0 to its hand at 80, 0. Pale, because the game gives each its colour: copper or blue
function arm(k){const e=canvas(112*k,56*k),c=e.getContext('2d');c.scale(k,k);c.translate(14,38);const pale=['#8d8d96','#b9b9c0','#dedee2','#ffffff'];
 tube(c,[[0,0],[34,-17],[80,0]],10,pale,5);shape(c,pale[1],c=>c.arc(34,-17,9,0,7),5.5);facet(c,pale[3],[[28,-19],[33,-23],[37,-20],[32,-15]]);shape(c,pale[0],c=>c.arc(80,0,8,0,7),5.5);shape(c,INK,c=>c.arc(80,0,2.6,0,7),0);return e.toDataURL();}
function gear(k){const e=canvas(56*k,56*k),c=e.getContext('2d');c.scale(k,k);c.translate(28,28);const P=[];for(let i=0;i<32;i++){const r=i%4<2?22:16,a=(i+(i%2?-.25:.25))/32*Math.PI*2;P.push([Math.cos(a)*r,Math.sin(a)*r]);}
 poly(c,'#b9b9c0',P,6);shape(c,'#ffffff',c=>c.arc(0,0,12,0,7),0);shape(c,INK,c=>c.arc(0,0,6,0,7),0);return e.toDataURL();}
// An eye or an ear's lamp: white, the game lights it
function lamp(k){const e=canvas(32*k,32*k),c=e.getContext('2d');c.scale(k,k);c.translate(16,16);shape(c,'#d2d2d8',c=>c.arc(0,0,9.5,0,7),4.5);shape(c,'#fff',c=>c.arc(-1.5,-1.5,5.5,0,7),0);return e.toDataURL();}
