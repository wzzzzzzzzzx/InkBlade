"use strict";

const character = byId("character"), paint = character.getContext("2d");
const plain = byId("plain"), spriteState = byId("sprite-state");
const bladeGuide = byId("blade-guide");
const art = broadswordSprites;
const background = "bamboo";
const paths = {
  ...Object.fromEntries(Object.entries(art.frames).map(([id,frame]) => [id,frame.file])),
  [background]:art.backdrop ?? "../../../../Assets/Sprites/SpriteImportLab/BambooMoon.png"
};
const spriteSlots = art.playback ?? {
  slash:[[0,"ready"],[5,"sweep-windup"],[10,"sweep-turn"],[12,"sweep-out"],[14,"sweep-brake"],[23,"ready"]],
  slam:[[0,"ready"],[5,"slam-overhead"],[11,"slam-drop"],[12,"slam-contact"],[14,"slam-weight"],[18,"slam-lift"],[26,"ready"]]
};
const references = Object.fromEntries(Object.entries(art.frames).map(([id,{clip,tick}]) =>
  [id,skeleton(clips.find(item => item.id === clip),tick)]));
const pictures = new Map();
const size = look.scale / art.pixelsPerUnit;

function loadSprite(id, path) {
  return new Promise((resolve,reject) => {
    const picture = new Image();
    picture.onload = () => { pictures.set(id,picture); resolve(); };
    picture.onerror = () => reject(new Error(path));
    picture.src = path;
  });
}

function characterBackground() {
  const picture = pictures.get(background);
  if (plain.checked || !picture) {
    paint.fillStyle = "#233530";
    paint.fillRect(0,0,look.width,look.height);
    paint.fillStyle = "#3e5850";
    paint.fillRect(0,look.floor,look.width,look.height-look.floor);
    paint.fillStyle = "#8aaa9d";
    paint.fillRect(0,look.floor,look.width,1);
    return;
  }
  const scale = Math.max(look.width/picture.width,look.height/picture.height);
  const width = scale*picture.width, height = scale*picture.height;
  paint.drawImage(picture,(look.width-width)/2,(look.height-height)/2,width,height);
  paint.fillStyle = "#14272444";
  paint.fillRect(0,0,look.width,look.height);
}

function artPlacement(clip, local, mark) {
  const [,id] = spriteSlots[clip.id].findLast(([start]) => local >= start);
  const frame = art.frames[id], reference = references[id];
  const anchoredFoot = id !== "ready";
  const root = anchoredFoot ? reference.hip[0] + mark[frame.side].toe[0] - reference[frame.side].toe[0] : mark.hip[0];
  const lift = anchoredFoot ? mark[frame.side].toe[1] - reference[frame.side].toe[1] : 0;
  const [centerX,floor] = point([root,lift]), [pivotX,pivotY] = art.pivotTopLeftPx;
  const left = centerX - pivotX*size, upper = floor - pivotY*size;
  const screen = ([x,y]) => [left+x*size,upper+y*size];
  return {id,left,upper,tip:screen(frame.tip),guard:screen(frame.guard),
    markers:frame.blade ? Object.fromEntries(Object.entries(frame.blade).map(([side,location]) => [side,screen(location)])) : null};
}

function glowLine(points, color, width) {
  paint.strokeStyle = color;
  paint.lineWidth = width;
  paint.lineJoin = paint.lineCap = "round";
  paint.beginPath();
  paint.moveTo(...points[0]);
  for (const coordinate of points.slice(1)) paint.lineTo(...coordinate);
  paint.stroke();
}

function sweepLight(clip, local, layer) {
  const slash = clip.id === "slash";
  const start = slash ? 10 : 11, end = slash ? 16 : 15;
  if (local < start || local >= end) return;
  const headTick = Math.min(local,12), from = slash ? 8.6 : 9.9;
  const sampledTip = point(skeleton(clip,headTick).tip);
  const offset = layer.tip.map((value,index) => value-sampledTip[index]);
  const points = Array.from({length:24},(_,index) => {
    const sampleTick = from+(headTick-from)*index/23;
    return point(skeleton(clip,sampleTick).tip).map((value,axis) => value+offset[axis]);
  });
  paint.save();
  paint.shadowBlur = 10;
  paint.shadowColor = slash ? "#61bdca" : "#e8a859";
  paint.globalAlpha = clamp((end-local)/2.7,0,1)*.83;
  glowLine(points,slash?"#70c8dd":"#e3aa60",7);
  glowLine(points,slash?"#e6f8ff":"#ffe6b9",2);
  paint.restore();
}

function impactLight(clip, local, layer, groundedBlade) {
  if (!clip.impact || local < clip.impact.tick || local >= clip.impact.tick+7) return;
  const age = local-clip.impact.tick;
  const [contactX] = groundedBlade ? layer.tip : point([clip.impact.forward,0]);
  const contactY = look.floor;
  paint.save();
  paint.strokeStyle = "#f4c182";
  paint.shadowBlur = 12;
  paint.shadowColor = "#e9a34e";
  paint.globalAlpha = .9*(1-age/7);
  paint.lineWidth = 2;
  paint.beginPath();
  paint.ellipse(contactX,contactY,9+age*7,2.8+age*.6,0,0,Math.PI*2);
  paint.stroke();
  for (const side of [-1,1]) {
    glowLine([[contactX+side*(4+age*2),contactY-1],
      [contactX+side*(13+age*5),contactY-5-age*2]],"#f7d29a",1.4);
  }
  paint.restore();
}

function drawCharacter({clip,local,mark,groundedBlade}) {
  const layer = artPlacement(clip,local,mark);
  characterBackground();
  paint.fillStyle = "#0b141368";
  paint.beginPath();
  paint.ellipse(...point([mark.hip[0],0]),38,4.5,0,0,Math.PI*2);
  paint.fill();
  if (controls.guides.checked) {
    sweepLight(clip,local,layer);
    impactLight(clip,local,layer,groundedBlade);
  }
  paint.drawImage(pictures.get(layer.id),layer.left,layer.upper,art.canvasPx[0]*size,art.canvasPx[1]*size);
  if (bladeGuide?.checked && layer.markers) {
    for (const [location,color] of [[layer.markers.edge,"#b9f5df"],[layer.markers.spine,"#f4b777"]]) {
      paint.beginPath();
      paint.arc(...location,4.4,0,2*Math.PI);
      paint.fillStyle=color;
      paint.fill();
      paint.strokeStyle="#18332f";
      paint.lineWidth=1.4;
      paint.stroke();
    }
  }
  const anchor = art.frames[layer.id].tick;
  spriteState.textContent = "角色图：" + (layer.id === "ready" ? "共用持刀接姿" : "段内刻度 "+anchor+" · "+layer.id)
    + (groundedBlade ? " · 刀尖贴地" : "");
}

plain.addEventListener("change",draw);
bladeGuide?.addEventListener("change",draw);
Promise.all(Object.entries(paths).map(([id,path]) => loadSprite(id,path).catch(error => {
  if (id !== background) throw error;
}))).then(() => {
  canvas.poseObserver = drawCharacter;
  draw();
}).catch(error => { spriteState.textContent = "角色图载入失败："+error.message; });
