"use strict";

const byId = id => document.getElementById(id);
const canvas = byId("stage"), context = canvas.getContext("2d");
const {clips, rig, tickRate} = broadswordRig;
const {duration, keyAt, skeleton, clamp} = broadswordMotion;
const controls = Object.fromEntries(["play","seek","speed","guides","loop"].map(id => [id,byId(id)]));
const phaseLabels = ["起手","活跃","收势"];
const markerKeys = new Set(["ready","slashCoil","slashLead","slashCut","slashBrake","link","slamCoil","slamDrop","slamLand","slamWeight","slamRelease","finish"]);
const look = {width:canvas.width, height:canvas.height, origin:458, floor:339, scale:103};
const ink = {body:"#324c46",near:"#b37621",far:"#ab597d",steel:"#215e58"};
let timeline = [], total = 0, tick = 0, previousTime = null;
let playing = !matchMedia("(prefers-reduced-motion: reduce)").matches;

const point = ([forward,up]) => [look.origin - forward * look.scale,look.floor - up * look.scale];

function trace(points) {
  context.beginPath();
  const first = point(points[0]);
  context.moveTo(...first);
  for (const coordinate of points.slice(1)) context.lineTo(...point(coordinate));
}

function line(points, color, width) {
  trace(points);
  context.lineCap = context.lineJoin = "round";
  context.lineWidth = width;
  context.strokeStyle = color;
  context.stroke();
}

function dot(coordinate, radius, color, fill = "#fafcf8") {
  context.beginPath();
  context.arc(...point(coordinate),radius,0,Math.PI*2);
  if (fill) {
    context.fillStyle = fill;
    context.fill();
  }
  context.strokeStyle = color;
  context.lineWidth = 1.5;
  context.stroke();
}

function field() {
  const {width,height,floor,origin,scale} = look;
  context.clearRect(0,0,width,height);
  context.fillStyle = "#eef4ec";
  context.fillRect(0,floor,width,height-floor);
  context.fillStyle = "#d0e0d6";
  context.fillRect(0,floor,width,1);
  for (let mark = origin % (scale/2); mark < width; mark += scale/2) context.fillRect(mark,floor+4,1,6);
  context.font = "13px system-ui,sans-serif";
  context.fillStyle = "#587369";
  context.fillText("← 进攻方向",19,floor+33);
}

function drawLimb(hip, limb, color, width) {
  line([hip,limb.knee,limb.ankle,limb.heel,limb.toe,limb.ankle],color,width);
  line([limb.upper,limb.elbow,limb.wrist],color,width);
  dot(limb.knee,3.5,color);
  dot(limb.elbow,3.5,color);
  if (limb.footAt[1] <= .001) dot(limb.toe,5.3,color,null);
}

function drawWeapon(mark) {
  trace(mark.blade);
  context.closePath();
  context.fillStyle = "#a5c7bf";
  context.fill();
  context.strokeStyle = ink.steel;
  context.lineWidth = 2.3;
  context.stroke();
  line(mark.blade.slice(4), "#e3f2e7", 1.8);
  line(mark.handle,"#304b45",6);
  line(mark.guard,ink.steel,4);
  dot(mark.far.wrist,4.7,ink.far);
  dot(mark.near.wrist,4.7,ink.near);
}

function drawGuides(clip, local, mark) {
  if (!controls.guides.checked) return;
  const onset = clip.id === "slash" ? 8 : 10;
  const [startup, active] = clip.phases, end = startup + active;
  if (local >= onset && local < end + 4) {
    const trail = Array.from({length:13}, (_,index) => {
      const target = clamp(local - (12 - index) * .52,onset,end);
      return skeleton(clip,target).tip;
    });
    const opacity = clamp((end + 4 - local) / 4,0,1);
    context.save();
    context.globalAlpha = .58 * opacity;
    line(trail,clip.id === "slash" ? "#8bbcaa" : "#d39a48",5);
    context.restore();
  }
  if (!clip.impact) return;
  const ground = [clip.impact.forward,0], elapsed = local - clip.impact.tick;
  const contact = mark.heel[1] < .001 && elapsed >= 0;
  const [groundX,groundY] = point(ground);
  if (elapsed >= 0 && elapsed <= 7) {
    context.beginPath();
    context.ellipse(groundX,groundY,15+elapsed*7,2.5+elapsed*.7,0,0,Math.PI*2);
    context.strokeStyle = "rgba(185,117,24,"+(.68*(1-elapsed/8))+")";
    context.lineWidth = 1.7;
    context.stroke();
  }
  line([[ground[0],-.07],[ground[0],.07]],"#bb8538",1.4);
  context.fillStyle = "#7e521a";
  context.fillText("砸地点 · 示意",groundX+9,groundY+21);
  if (contact) dot(mark.heel,5,"#ae6c1e","#fff3d8");
}

function positionAt(value) {
  const time = Math.min(value,total);
  const entry = timeline.find(item => time < item.stop) ?? timeline.at(-1);
  return {entry, local:time-entry.start, time};
}

function draw() {
  const {entry,local,time} = positionAt(tick), {clip} = entry;
  const [startup,active] = clip.phases, phase = local < startup ? 0 : local < startup+active ? 1 : 2;
  const mark = skeleton(clip,local);
  field();
  drawGuides(clip,local,mark);
  drawLimb(mark.hip,mark.far,ink.far,3.7);
  line([mark.hip,mark.shoulder,mark.head],ink.body,5.5);
  dot(mark.hip,4,ink.body);
  drawLimb(mark.hip,mark.near,ink.near,4.7);
  drawWeapon(mark);
  dot(mark.head,rig.headRadius*look.scale,ink.body);
  line([[mark.head[0]+.07,mark.head[1]],[mark.head[0]+.158,mark.head[1]-.023]],ink.body,2.8);
  const [, ,label] = clip.keys[keyAt(clip,local)];
  const groundedBlade = clip.impact && mark.heel[1] < .001 && local >= clip.impact.tick;
  byId("pose").textContent = clip.label + " · " + label;
  byId("clock").textContent = Math.floor(time) + " / " + total + " · 段内 " + Math.floor(local)
    + " · " + phaseLabels[phase] + (groundedBlade ? " · 刀刃贴地" : "");
  controls.seek.value = Math.floor(time);
  controls.seek.setAttribute("aria-valuetext",byId("clock").textContent);
  for (const bar of byId("phases").children) {
    bar.classList.toggle("current",bar.dataset.clip === clip.id && Number(bar.dataset.phase) === phase);
  }
  canvas.poseObserver?.({clip,local,mark,phase,groundedBlade});
}

function setPlaying(value) {
  playing = value;
  previousTime = null;
  controls.play.textContent = playing ? "暂停" : tick >= total ? "重播" : "播放";
}

function seek(time) {
  tick = clamp(time,0,total);
  setPlaying(false);
  draw();
}

function setup(mode) {
  const selected = mode === "combo" ? clips : clips.filter(clip => clip.id === mode);
  total = 0;
  timeline = selected.map(clip => {
    const start = total;
    total += duration(clip);
    return {clip,start,stop:total};
  });
  controls.seek.max = total;
  byId("phases").replaceChildren(...timeline.flatMap(({clip}) => clip.phases.map((length,index) => {
    const bar = document.createElement("span");
    bar.textContent = phaseLabels[index] + " " + length;
    bar.dataset.clip = clip.id;
    bar.dataset.phase = index;
    bar.style.flexGrow = length;
    if (index === 1) bar.className = "swing";
    return bar;
  })));
  byId("markers").replaceChildren(...timeline.flatMap(({clip,start},index) => clip.keys
    .filter(([,id]) => markerKeys.has(id) && !(id === "link" && index === 0 && mode === "combo"))
    .map(([time,,label]) => {
      const button = document.createElement("button");
      button.type = "button";
      button.textContent = label;
      button.addEventListener("click",() => seek(start+time));
      return button;
    })));
  byId("note").textContent = mode === "combo"
    ? "横展 26 + 砸地 30 = 56 个 60 Hz 刻度。⅔× 只改变预览速度；砸地活跃 5／收势 13 是预览拆分。"
    : selected[0].note + (selected[0].timing ? " " + selected[0].timing : "");
  tick = 0;
  setPlaying(playing);
  draw();
}

const modes = [...document.querySelectorAll("[data-mode]")];
for (const button of modes) button.addEventListener("click",() => {
  for (const other of modes) other.setAttribute("aria-pressed",String(other === button));
  setup(button.dataset.mode);
});
controls.play.addEventListener("click",() => {
  if (!playing && tick >= total) tick = 0;
  setPlaying(!playing);
  draw();
});
controls.seek.addEventListener("input",() => seek(Number(controls.seek.value)));
controls.guides.addEventListener("change",draw);
byId("back").addEventListener("click",() => seek(Math.ceil(tick)-1));
byId("next").addEventListener("click",() => seek(Math.floor(tick)+1));
setup("combo");

function advance(now) {
  if (playing) {
    if (previousTime !== null) tick += Math.min(65,now-previousTime)*tickRate/1000*Number(controls.speed.value);
    previousTime = now;
    if (!controls.loop.checked && tick >= total) seek(total);
    else {
      if (tick >= total + 24 * Number(controls.speed.value)) tick = 0;
      draw();
    }
  }
  requestAnimationFrame(advance);
}
requestAnimationFrame(advance);
