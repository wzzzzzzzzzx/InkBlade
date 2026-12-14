"use strict";

const characterCanvas = byId("character");
const painter = characterCanvas.getContext("2d");
const [artWidth, artHeight] = followupSprites.canvasPx;
const [pivotX, pivotY] = followupSprites.pivotTopLeftPx;
const pixelsPerUnit = followupSprites.pixelsPerUnit;
const artFrames = followupSprites.frames;
const imagePaths = {
  ...Object.fromEntries(Object.entries(artFrames).map(([id, item]) => [id,item.file])),
  ready:"../Frames/slash-00.png",
  jump:"../../../../../Assets/Sprites/Practice/LingshuangJump.png",
  bamboo:"../../../../../Assets/Sprites/SpriteImportLab/BambooMoon.png"
};
const timelines = {
  air:[[0,"jump"],[8,"air-slash"],[13,"air-recover"]],
  parry:[[0,"ready"],[2,"parry"],[17,"ready"]],
  counter:[[0,"parry"],[5,"counter-thrust"],[10,"counter-recover"],[14,"ready"]],
  hit:[[0,"ready"],[3,"hit-recoil"],[14,"ready"]],
  down:[[0,"hit-recoil"],[17,"knockdown"]]
};
const loaded = new Map();

function spriteImage(id, file) {
  return new Promise((resolve, reject) => {
    const picture = new Image();
    picture.onload = () => { loaded.set(id,picture); resolve(); };
    picture.onerror = () => reject(new Error(file));
    picture.src = file;
  });
}

function stageBackground() {
  const picture = loaded.get("bamboo");
  const factor = Math.max(characterCanvas.width / picture.width, characterCanvas.height / picture.height);
  const width = picture.width * factor, height = picture.height * factor;
  painter.drawImage(picture, (characterCanvas.width-width)/2, (characterCanvas.height-height)/2, width, height);
  painter.fillStyle = "#14272438";
  painter.fillRect(0,0,characterCanvas.width,characterCanvas.height);
}

function strokeSprite(points, width, color) {
  painter.beginPath();
  for (const [index, point] of points.entries()) {
    if (index===0) painter.moveTo(...point);
    else painter.lineTo(...point);
  }
  painter.lineCap = "round";
  painter.lineJoin = "round";
  painter.lineWidth = width;
  painter.strokeStyle = color;
  painter.stroke();
}

function placedArt(clip, tick, mark, id) {
  const art = artFrames[id];
  const size = cameraScale() / pixelsPerUnit;
  const rigMark = art ? skeleton(poses[art.pose]) : null;
  const shiftX = (clip.id==="air" || clip.id==="down" || !art) ? mark.hip[0] : rigMark.hip[0];
  const flip = clip.id==="down" && id==="hit-recoil";
  const angle = flip ? clamp(rigMark.lean - mark.lean, 0, radians(66)) : 0;
  if (flip) {
    const pivot = canvasPoint(mark.hip);
    const supportIndex = angle / radians(5);
    const lower = Math.floor(supportIndex), upper = Math.ceil(supportIndex);
    const support = Math.max(art.floorSupport[lower],art.floorSupport[upper]);
    const supportFloor = canvasPoint([0,0])[1] - support * size;
    const [hipX,hipY] = art.hip;
    painter.save();
    painter.translate(pivot[0],Math.min(pivot[1],supportFloor));
    painter.rotate(angle);
    painter.drawImage(loaded.get(id),-hipX*size,-hipY*size,artWidth*size,artHeight*size);
    painter.restore();
    return null;
  }
  if (id==="jump") {
    const [centerX,bottom] = canvasPoint([mark.hip[0]-.13,Math.min(mark.near.toe[1],mark.far.toe[1])]);
    const jump = loaded.get(id);
    painter.drawImage(jump,125,45,493,602,centerX-171*size,bottom-467*size,374*size,467*size);
    return null;
  }
  const lift = clip.id==="air" && rigMark ? mark.hip[1]-rigMark.hip[1] : 0;
  const [centerX,centerY] = canvasPoint([shiftX,lift]);
  const left = centerX-pivotX*size, top = centerY-pivotY*size;
  painter.drawImage(loaded.get(id),left,top,artWidth*size,artHeight*size);
  if (!art) return null;
  const place = ([x,y]) => [left+x*size,top+y*size];
  const world = ([x,y]) => [shiftX+(pivotX-x)/pixelsPerUnit,lift+(pivotY-y)/pixelsPerUnit];
  return {guard:place(art.guard),tip:place(art.tip),worldGuard:world(art.guard),worldTip:world(art.tip)};
}

function stageTarget() {
  const [[back,front],[base,top]] = [dummy.forward,dummy.up];
  const [left,upper] = canvasPoint([front,top]), [right,lower] = canvasPoint([back,base]);
  painter.fillStyle = "#d9eeea46";
  painter.fillRect(left,upper,right-left,lower-upper);
  painter.strokeStyle = "#dae9e2";
  painter.lineWidth = 1.3;
  painter.strokeRect(left,upper,right-left,lower-upper);
  painter.beginPath();
  painter.arc(...canvasPoint([(back+front)/2,1.65]),cameraScale()*.11,0,Math.PI*2);
  painter.stroke();
  for (const foot of [back,front]) strokeSprite([canvasPoint([foot,base]),canvasPoint([foot,0])],2,painter.strokeStyle);
}

function swordFx(clip, tick, mark, blade) {
  if (!controls.effects.checked || !blade) return;
  painter.save();
  painter.shadowBlur = 14;
  painter.shadowColor = "#70d7ff";
  if (clip.id==="air" && tick>=8 && tick<12) {
    const rigTip = canvasPoint(mark.tip);
    const delta = blade.tip.map((value,axis) => value-rigTip[axis]);
    const trail = Array.from({length:10},(_,index) => {
      const phase = Math.max(4,Math.min(8.25,tick)-(9-index)*.45);
      return canvasPoint(skeleton(sample(clip,phase)).tip).map((value,axis) => value+delta[axis]);
    });
    painter.globalAlpha = clamp((12-tick)/4,.15,1);
    strokeSprite(trail,6,"#77d9fa");
    strokeSprite(trail,1.6,"#dcf9ff");
  } else if (clip.id==="parry" && tick>=2 && tick<12) {
    strokeSprite([blade.guard,blade.tip],4.1,"#bbf4ff99");
  } else if (clip.id==="counter" && tick>=5 && tick<8) {
    painter.globalAlpha = (8-tick)/3;
    const lead = [blade.tip[0]-18,blade.tip[1]];
    strokeSprite([blade.guard,lead],4,"#9de5ff");
    strokeSprite([blade.tip,lead],1.7,"#ebffff");
  }
  painter.restore();
}

function drawSpriteStage(clip, tick, mark, windowAtTick) {
  stageBackground();
  const showTarget = clip.id==="air" && controls.target.checked;
  if (showTarget) stageTarget();
  const [shadowX,shadowY] = canvasPoint([mark.hip[0],0]);
  painter.fillStyle = "#07151270";
  painter.beginPath();
  painter.ellipse(shadowX,shadowY,clip.id==="down"?45:26,4.3,0,0,2*Math.PI);
  painter.fill();
  const [,id] = timelines[clip.id].findLast(([start])=>start<=tick);
  const blade = placedArt(clip,tick,mark,id);
  const contact = showTarget && windowAtTick && blade ?
    targetContact({guard:blade.worldGuard,tip:blade.worldTip}) : null;
  swordFx(clip,tick,mark,blade);
  if (contact) {
    painter.fillStyle = "#b9fae3";
    painter.beginPath();
    painter.arc(...canvasPoint(contact),4.5,0,Math.PI*2);
    painter.fill();
  }
  byId("assets-state").textContent = id==="ready" || id==="jump" ?
    "角色侧：复用已有待机／跳姿。" :
    "角色侧：" + id + (contact ? " · 剑刃与参照靶相交（示意）。" : " · 角色关键图。");
}

Promise.all(Object.entries(imagePaths).map(([id,file])=>spriteImage(id,file))).then(()=>{
  canvas.poseObserver = drawSpriteStage;
  draw();
}).catch(error=>{
  byId("assets-state").textContent = "载入失败：" + error.message;
});
