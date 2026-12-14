"use strict";

const byId = id=>document.getElementById(id);
const sideCanvas = byId("stage"), topCanvas = byId("top");
const sideContext = sideCanvas.getContext("2d"), topContext = topCanvas.getContext("2d");
const {clips,rig,tickRate} = dualBladesRig;
const {duration,keyAt,skeleton,clamp} = dualBladesMotion;
const controls = Object.fromEntries(["play","seek","speed","guides","edges","loop"].map(id=>[id,byId(id)]));
const palette = {
  body:"#324d44",
  right:{line:"#a66a1b",fill:"#ecc790",bevel:"#fff0bd",trail:"#cf974f"},
  left:{line:"#a44376",fill:"#e0abcb",bevel:"#ffe0f3",trail:"#c56b9c"}
};
const dimensions = {sideOrigin:610,floor:326,scale:137,topCenter:[150,180],topScale:97};
const sidePoint = ([forward,up,depth])=>[
  dimensions.sideOrigin-(forward-.28*depth)*dimensions.scale,
  dimensions.floor-(up-.115*depth)*dimensions.scale
];
const overheadPoint = root=>([forward,,depth])=>[
  dimensions.topCenter[0]-(forward-root)*dimensions.topScale,
  dimensions.topCenter[1]+depth*dimensions.topScale
];
const phaseNames = ["起手","活跃","收势"];
const modes = [...document.querySelectorAll("[data-mode]")];
let timeline = [], total = 0, tick = 0, previousTime = null, markerClip;
let playing = !matchMedia("(prefers-reduced-motion: reduce)").matches;

function trace(context,project,points) {
  context.beginPath();
  context.moveTo(...project(points[0]));
  for (const position of points.slice(1)) context.lineTo(...project(position));
}

function line(context,project,points,ink,width) {
  trace(context,project,points);
  context.lineCap = context.lineJoin = "round";
  context.strokeStyle = ink;
  context.lineWidth = width;
  context.stroke();
}

function dot(context,project,where,radius,ink,fill) {
  context.beginPath();
  context.arc(...project(where),radius,0,2*Math.PI);
  if (fill) {
    context.fillStyle = fill;
    context.fill();
  }
  context.lineWidth = 1.6;
  context.strokeStyle = ink;
  context.stroke();
}

function backdrop(clip,pose) {
  const floor = dimensions.floor;
  sideContext.clearRect(0,0,sideCanvas.width,sideCanvas.height);
  sideContext.fillStyle = "#eff4eb";
  sideContext.fillRect(0,floor,sideCanvas.width,sideCanvas.height-floor);
  sideContext.fillStyle = "#ccddd1";
  sideContext.fillRect(0,floor,sideCanvas.width,1);
  for (let mark=dimensions.sideOrigin%(dimensions.scale/2);mark<sideCanvas.width;mark+=dimensions.scale/2)
    sideContext.fillRect(mark,floor+4,1,7);
  sideContext.font = "13px system-ui,sans-serif";
  sideContext.fillStyle = "#557167";
  sideContext.fillText("← 进攻方向",17,floor+31);
  if (clip.id==="thrust" && controls.guides.checked) {
    const [from] = skeleton(clip,0).hip;
    const [current] = pose.hip;
    const destination = [current,-.14,0];
    line(sideContext,sidePoint,[[from,-.14,0],destination],"#5d8d7a",2);
    line(sideContext,sidePoint,[[current-.065,-.105,0],destination,[current-.065,-.175,0]],"#5d8d7a",1.7);
    sideContext.fillText("前冲轨迹",...sidePoint([from-.10,-.25,0]));
  }
  topContext.clearRect(0,0,topCanvas.width,topCanvas.height);
  const [centerX,centerY] = dimensions.topCenter;
  topContext.strokeStyle = "#d6e3d8";
  topContext.lineWidth = 1;
  for (const radius of [.44,.88,1.28]) {
    topContext.beginPath();
    topContext.arc(centerX,centerY,radius*dimensions.topScale,0,2*Math.PI);
    topContext.stroke();
  }
  topContext.strokeRect(15,centerY,topCanvas.width-30,0);
  topContext.strokeRect(centerX,39,0,topCanvas.height-72);
  topContext.font = "13px system-ui,sans-serif";
  topContext.fillStyle = "#557167";
  topContext.fillText("← 进攻方向",17,26);
  topContext.fillText("纵深 ↑ 远侧",17,topCanvas.height-31);
  topContext.fillText("↓ 近侧",17,topCanvas.height-13);
}

function trajectories(clip,local) {
  if (!controls.guides.checked) return [];
  return clip.trails.flatMap(({hand,from,to})=>{
    if (local<from+.2 || local>=to+3) return [];
    const last = Math.min(local,to), first = Math.max(from,last-4);
    const marks = Array.from({length:19},(_,index)=>skeleton(clip,first+(last-first)*index/18)[hand].blade.tip);
    return [{marks,hand,alpha:.58*clamp((to+3-local)/3,0,1)}];
  });
}

function paintTrails(context,project,trails) {
  for (const {marks,hand,alpha} of trails) {
    context.save();
    context.globalAlpha = alpha;
    line(context,project,marks,palette[hand].trail,4.5);
    context.restore();
  }
}

function blade(context,project,weapon,color) {
  trace(context,project,[...weapon.spine,...weapon.bevel.slice().reverse()]);
  context.closePath();
  context.fillStyle = color.fill;
  context.strokeStyle = color.line;
  context.lineWidth = 1.65;
  context.fill();
  context.stroke();
  if (controls.edges.checked) {
    line(context,project,weapon.bevel,color.line,3.8);
    line(context,project,weapon.bevel,color.bevel,2.2);
  }
  line(context,project,[weapon.pommel,weapon.guard],palette.body,3.5);
  line(context,project,weapon.guardCross,color.line,3.4);
  dot(context,project,weapon.grip,3.2,color.line,color.fill);
}

function drawSide(mark,trails) {
  paintTrails(sideContext,sidePoint,trails);
  const bodyDepth = side=>(side.upper[2]+side.foot[2]+side.wrist[2])/3;
  const limbs = ["right","left"].sort((first,second)=>bodyDepth(mark[first])-bodyDepth(mark[second]));
  const part = (hand,width)=>{
    const side = mark[hand], color = palette[hand];
    line(sideContext,sidePoint,[side.socket,side.knee,side.ankle,side.heel,side.toe,side.ankle],color.line,width);
    line(sideContext,sidePoint,[side.upper,side.elbow,side.wrist],color.line,width);
    for (const joint of [side.knee,side.elbow]) dot(sideContext,sidePoint,joint,3.7,color.line,"#fafcf8");
    if (side.grounded) dot(sideContext,sidePoint,side.foot,5,color.line);
    blade(sideContext,sidePoint,side.blade,color);
  };
  part(limbs[0],4.1);
  line(sideContext,sidePoint,[mark.hip,mark.shoulder,mark.head],palette.body,5.8);
  line(sideContext,sidePoint,[mark.left.upper,mark.right.upper],palette.body,3.4);
  part(limbs[1],5.1);
  dot(sideContext,sidePoint,mark.hip,3.8,palette.body,"#fafcf8");
  dot(sideContext,sidePoint,mark.head,rig.headRadius*dimensions.scale,palette.body,"#fafcf8");
  const facing = amount=>mark.head.map((value,axis)=>value+mark.forward[axis]*amount);
  line(sideContext,sidePoint,[facing(.073),facing(.171)],palette.body,3);
}

function drawTop(mark,trails) {
  const project = overheadPoint(mark.hip[0]);
  paintTrails(topContext,project,trails);
  for(const hand of ["left","right"]){
    const side = mark[hand], color = palette[hand];
    line(topContext,project,[side.upper,side.elbow,side.wrist],color.line,3);
    dot(topContext,project,side.foot,5.2,color.line,side.grounded?null:"#fdf9ef");
    blade(topContext,project,side.blade,color);
  }
  line(topContext,project,[mark.left.upper,mark.right.upper],palette.body,4.8);
  dot(topContext,project,mark.hip,7,palette.body,"#eef6ee");
  const nose = mark.hip.map((value,axis)=>value+.266*mark.forward[axis]);
  line(topContext,project,[mark.hip,nose],palette.body,2.8);
  dot(topContext,project,nose,2.4,palette.body,palette.body);
}

function current(value) {
  const time = Math.min(value,total);
  const entry = timeline.find(item=>time<item.end) ?? timeline.at(-1);
  return {entry,time,local:time-entry.start};
}

function draw() {
  const {entry,time,local} = current(tick), {clip} = entry, mark = skeleton(clip,local);
  const trails = trajectories(clip,local);
  backdrop(clip,mark);
  drawSide(mark,trails);
  if (!topCanvas.hidden) drawTop(mark,trails);
  const [startup,active] = clip.phases, phase = local<startup?0:local<startup+active?1:2;
  byId("pose").textContent = clip.label+" · "+clip.keys[keyAt(clip,local)][2];
  byId("clock").textContent = Math.floor(time)+" / "+total+" · 段内 "+Math.floor(local)+" · "+phaseNames[phase]
    +" · "+(time/tickRate).toFixed(2)+" 秒";
  controls.seek.value = Math.floor(time);
  controls.seek.setAttribute("aria-valuetext",byId("clock").textContent);
  if (markerClip !== clip) {
    markerClip = clip;
    byId("markers").replaceChildren(...clip.keys.map(([position,,label])=>{
      const button = document.createElement("button");
      button.type="button";
      button.textContent=label;
      button.addEventListener("click",()=>seek(entry.start+position));
      return button;
    }));
    byId("note").textContent=clip.note+" 第 2–5 段的活跃／收势拆分仅供美术预览。";
    for(const button of byId("segments").children)button.setAttribute("aria-pressed",String(button.dataset.clip===clip.id));
  }
  sideCanvas.poseObserver?.({clip,local,mark,trails});
}

function setPlaying(value) {
  playing = value;
  previousTime = null;
  controls.play.textContent = value ? "暂停" : tick>=total?"重播":"播放";
}

function seek(value) {
  tick = clamp(value,0,total);
  setPlaying(false);
  draw();
}

function setup(mode) {
  const selected = mode==="combo"?clips:clips.filter(clip=>clip.id===mode);
  total = 0;
  timeline = selected.map(clip=>{
    const start = total;
    total += duration(clip);
    return {clip,start,end:total};
  });
  markerClip = null;
  tick = 0;
  controls.seek.max = total;
  byId("segments").replaceChildren(...timeline.map(({clip,start})=>{
    const button = document.createElement("button");
    button.type="button";
    button.dataset.clip=clip.id;
    button.textContent=clip.label.split(" · ")[1]+" "+duration(clip);
    button.style.flexGrow=duration(clip);
    button.addEventListener("click",()=>seek(start));
    return button;
  }));
  for(const button of modes)button.setAttribute("aria-pressed",String(button.dataset.mode===mode));
  setPlaying(playing);
  draw();
}

for (const button of modes) button.addEventListener("click",()=>setup(button.dataset.mode));
controls.play.addEventListener("click",()=>{
  if(!playing && tick>=total)tick=0;
  setPlaying(!playing);
  draw();
});
controls.seek.addEventListener("input",()=>seek(Number(controls.seek.value)));
controls.guides.addEventListener("change",draw);
controls.edges.addEventListener("change",draw);
byId("back").addEventListener("click",()=>seek(Math.ceil(tick)-1));
byId("next").addEventListener("click",()=>seek(Math.floor(tick)+1));
setup("combo");

function advance(now) {
  if (playing) {
    const speed = Number(controls.speed.value);
    if(previousTime!==null)tick += Math.min(65,now-previousTime)*tickRate/1000*speed;
    previousTime=now;
    if(!controls.loop.checked && tick>=total)seek(total);
    else {
      if(tick>=total+24*speed)tick=0;
      draw();
    }
  }
  requestAnimationFrame(advance);
}
requestAnimationFrame(advance);
