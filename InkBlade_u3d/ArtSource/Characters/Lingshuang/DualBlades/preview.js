"use strict";

const characterCanvas = byId("character"), painter = characterCanvas.getContext("2d");
const qiToggle = byId("qi"), plain = byId("plain"), output = byId("art-state");
const data = dualBladesSprites, {frames,playback,projectile} = data;
const images = new Map();
const factor = dimensions.scale/data.pixelsPerUnit;
const references = Object.fromEntries(Object.entries(frames).map(([id,frame])=>
  [id,skeleton(clips.find(item=>item.id===frame.clip),frame.tick)]));
const background = "../../../../Assets/Sprites/SpriteImportLab/BambooMoon.png";

function image(file) {
  return new Promise((resolve,reject)=>{
    const asset = new Image();
    asset.onload = ()=>{images.set(file,asset);resolve();};
    asset.onerror = ()=>reject(new Error(file));
    asset.src = file;
  });
}

function backdropCharacter() {
  const texture = images.get(background), {width,height} = characterCanvas;
  if (!texture || plain.checked) {
    painter.fillStyle = "#243630";
    painter.fillRect(0,0,width,height);
    painter.fillStyle = "#48635a";
    painter.fillRect(0,dimensions.floor,width,height-dimensions.floor);
    painter.fillStyle = "#87a297";
    painter.fillRect(0,dimensions.floor,width,1);
    return;
  }
  const ratio = Math.max(width/texture.width,height/texture.height);
  const scaledWidth = texture.width*ratio, scaledHeight = texture.height*ratio;
  painter.drawImage(texture,(width-scaledWidth)/2,(height-scaledHeight)/2,scaledWidth,scaledHeight);
  painter.fillStyle = "#192d2840";
  painter.fillRect(0,0,width,height);
}

function placedFrame(clip,tick,mark) {
  const [,id] = playback[clip.id].findLast(([time])=>time<=tick);
  const frame = frames[id], reference = references[id];
  const relative = id==="ready" ? [mark.hip[0],0,0] : mark[frame.support].foot.map((value,axis)=>
    value-reference[frame.support].foot[axis]+(axis===0?reference.hip[0]:0));
  const [screenX,screenY] = sidePoint(relative), [pivotX,pivotY] = data.pivotTopLeftPx;
  const left = screenX-pivotX*factor, top = screenY-pivotY*factor;
  const onCanvas = ([pixelX,pixelY])=>[left+pixelX*factor,top+pixelY*factor];
  const tips = Object.fromEntries(Object.entries(frame.tips).map(([hand,pin])=>[hand,onCanvas(pin)]));
  return {id,frame,left,top,tips};
}

function pathStroke(points,ink,width) {
  painter.beginPath();
  painter.moveTo(...points[0]);
  for(const coordinate of points.slice(1))painter.lineTo(...coordinate);
  painter.lineCap=painter.lineJoin="round";
  painter.strokeStyle=ink;
  painter.lineWidth=width;
  painter.stroke();
}

function paintKnifeLight(trails,layer,mark) {
  for(const {hand,marks,alpha} of trails) {
    const target = layer.tips[hand], rigTip = sidePoint(mark[hand].blade.tip);
    const displacement = target?.map((value,axis)=>value-rigTip[axis])??[0,0];
    const points = marks.map(markPoint=>sidePoint(markPoint).map((value,axis)=>value+displacement[axis]));
    const color = hand==="right"?"#68cbe9":"#b99be9";
    painter.save();
    painter.globalAlpha = alpha*.83;
    painter.shadowBlur=8;
    painter.shadowColor=color;
    pathStroke(points,color,5.2);
    pathStroke(points,"#eff7ff",1.55);
    painter.restore();
  }
}

function qiAt(clip,local) {
  if(!qiToggle.checked || clip.id!==projectile.clip || local<projectile.emit || local>=projectile.emit+projectile.travelTicks) return null;
  const emission = placedFrame(clip,projectile.emit,skeleton(clip,projectile.emit)).tips[projectile.hand];
  const progress = (local-projectile.emit)/projectile.travelTicks;
  return {x:emission[0]-progress*projectile.travelUnits*dimensions.scale,y:emission[1],
    progress,opacity:clamp((1-progress)*3.2,0,1)};
}

function paintSwordQi(effect) {
  if(!effect) return;
  const texture = images.get(projectile.file);
  const width = dimensions.scale*projectile.widthUnits*(.72+.28*clamp(effect.progress*2.5,0,1));
  const height = width*texture.height/texture.width;
  painter.save();
  painter.globalAlpha=effect.opacity;
  painter.drawImage(texture,effect.x-width*projectile.nose[0],effect.y-height*projectile.nose[1],width,height);
  painter.restore();
}

function drawCharacter({clip,local,mark,trails}) {
  const layer = placedFrame(clip,local,mark), flying = qiAt(clip,local);
  backdropCharacter();
  const [shadowX,shadowY] = sidePoint([mark.hip[0],0,0]);
  painter.beginPath();
  painter.ellipse(shadowX,shadowY+1,33,4.5,0,0,2*Math.PI);
  painter.fillStyle = "#132a2560";
  painter.fill();
  if(controls.guides.checked)paintKnifeLight(trails,layer,mark);
  painter.drawImage(images.get(layer.frame.file),layer.left,layer.top,
    data.canvasPx[0]*factor,data.canvasPx[1]*factor);
  paintSwordQi(flying);
  output.textContent = "角色关键图："+layer.frame.label+(flying?" · 穿刺剑气飞行（美术试演）":"");
}

const files = new Set([...Object.values(frames).map(frame=>frame.file),projectile.file]);
Promise.all([...Array.from(files,image),image(background).catch(()=>{})]).then(()=>{
  sideCanvas.poseObserver = drawCharacter;
  for(const check of [qiToggle,plain])check.addEventListener("change",draw);
  draw();
}).catch(error=>{output.textContent="素材载入失败："+error.message;});
