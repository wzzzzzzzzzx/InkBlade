"use strict";

const byId = id => document.getElementById(id);
const canvas = byId("rig"), context = canvas.getContext("2d");
const controls = {
  play:byId("play"), seek:byId("seek"), speed:byId("speed"), effects:byId("fx"), target:byId("target")
};
const {clips, poses, rig, tickRate} = followupsRig;
const radians = angle => angle * Math.PI / 180;
const clamp = (value, lower, upper) => Math.max(lower, Math.min(upper, value));
const tangent = (before, after) => before * after > 0 ? 2 * before * after / (before + after) : 0;
const fields = Object.keys(followupsRig.fields);
const floor = 345, origin = 465;
const colors = {near:"#aa7016", far:"#b75885", body:"#304b43", blade:"#18837e", accent:"#72cebc"};
const dummy = {forward:[1.02,1.45], up:[.75,1.48]};
let active = clips[0], frame = 0, previousTime = null;
let playing = !matchMedia("(prefers-reduced-motion: reduce)").matches;

function sample(clip, tick) {
  const index = clip.keys.findLastIndex(([time]) => time <= tick);
  const [fromTick, fromPose] = clip.keys[index];
  const next = clip.keys[index + 1];
  if (!next || tick === fromTick) return poses[fromPose];
  const [toTick, toPose] = next;
  const before = clip.keys[index - 1], after = clip.keys[index + 2];
  const duration = toTick - fromTick;
  const u = clamp((tick - fromTick) / duration, 0, 1), squared = u ** 2, cubed = u ** 3;
  return Object.fromEntries(fields.map(field => [field, poses[fromPose][field].map((start, axis) => {
    const end = poses[toPose][field][axis], slope = (end - start) / duration;
    const enter = before ? tangent((start - poses[before[1]][field][axis]) / (fromTick - before[0]), slope) : 0;
    const exit = after ? tangent(slope, (poses[after[1]][field][axis] - end) / (after[0] - toTick)) : 0;
    return (2 * cubed - 3 * squared + 1) * start + (cubed - 2 * squared + u) * duration * enter
      + (-2 * cubed + 3 * squared) * end + (cubed - squared) * duration * exit;
  })]));
}

function hinge(start, end, upper, lower, bend) {
  const [dx, dy] = end.map((coordinate, axis) => coordinate - start[axis]);
  const distance = clamp(Math.hypot(dx, dy), Math.abs(upper - lower) + .0001, upper + lower - .0001);
  const offset = Math.acos(clamp((upper ** 2 + distance ** 2 - lower ** 2) / (2 * upper * distance), -1, 1));
  const angle = Math.atan2(dy, dx) + bend * offset;
  return [start[0] + upper * Math.cos(angle), start[1] + upper * Math.sin(angle)];
}

function skeleton(pose) {
  const [forward, height, degrees, twist] = pose.body;
  const lean = radians(degrees), axial = [Math.sin(lean), Math.cos(lean)];
  const hip = [forward, height];
  const shoulder = axial.map((value, axis) => hip[axis] + value * rig.torso);
  const head = axial.map((value, axis) => shoulder[axis] + value * rig.headOffset);
  const limb = (offset, side) => {
    const [foot, lift] = pose.feet.slice(offset, offset + 2);
    const ankle = [foot, lift + rig.ankleHeight];
    const upper = [shoulder[0] + twist * side, shoulder[1] + side * .018];
    const wrist = [upper[0] + pose.hands[offset], upper[1] + pose.hands[offset + 1]];
    return {
      upper, wrist, ankle, heel:[foot - .075,lift], toe:[foot + .12,lift],
      knee:hinge(hip, ankle, rig.thigh, rig.shin, 1),
      elbow:hinge(upper, wrist, rig.upperArm, rig.forearm, side === 1 ? -1 : 1),
      grounded:lift <= .001
    };
  };
  const near = limb(0, 1), far = limb(2, -1);
  const [yaw, pitch] = pose.blade.map(radians);
  const depth = Math.sin(yaw) * Math.cos(pitch);
  const sword = [Math.cos(yaw) * Math.cos(pitch) - .13 * depth, Math.sin(pitch) + .14 * depth];
  const bladeAt = distance => near.wrist.map((coordinate, axis) => coordinate + sword[axis] * distance);
  const guard = bladeAt(.10), tip = bladeAt(rig.bladeLength);
  return {hip, shoulder, head, near, far, lean, sword, guard, tip, pommel:bladeAt(-.12)};
}

function canvasPoint([forward, height]) {
  const scale = cameraScale();
  return [origin - forward * scale, floor - height * scale];
}

function cameraScale() {
  return active.id === "air" ? 91 : 116;
}

function line(points, color, width) {
  context.beginPath();
  points.forEach((point, index) => context[index === 0 ? "moveTo" : "lineTo"](...canvasPoint(point)));
  context.strokeStyle = color;
  context.lineJoin = context.lineCap = "round";
  context.lineWidth = width;
  context.stroke();
}

function dot(point, radius, color, fill) {
  context.beginPath();
  context.arc(...canvasPoint(point), radius, 0, 2 * Math.PI);
  if (fill) { context.fillStyle = fill; context.fill(); }
  context.strokeStyle = color;
  context.lineWidth = 1.6;
  context.stroke();
}

function drawLimb(limb, hip, color, width) {
  line([hip, limb.knee, limb.ankle, limb.heel, limb.toe, limb.ankle], color, width);
  line([limb.upper, limb.elbow, limb.wrist], color, width);
  for (const joint of [limb.knee, limb.elbow]) dot(joint, 3.6, color, "#fff");
  if (limb.grounded) dot(limb.toe, 5.3, color);
}

function drawSword(mark) {
  const length = Math.max(.3, Math.hypot(...mark.sword));
  const cross = [-mark.sword[1] * .065 / length, mark.sword[0] * .065 / length];
  line([mark.pommel, mark.guard], colors.body, 5);
  line([mark.guard, mark.tip], colors.blade, 4);
  line([mark.guard, mark.tip], "#b4ede1", 1.4);
  line([-1,1].map(side => mark.guard.map((coordinate, axis) => coordinate + side * cross[axis])), colors.blade, 3);
  dot(mark.tip, 2.5, colors.blade, colors.blade);
}

function targetContact({guard, tip}) {
  let enter = 0, exit = 1;
  const direction = tip.map((value, axis) => value - guard[axis]);
  for (const [axis, [low, high]] of [dummy.forward, dummy.up].entries()) {
    const start = guard[axis], change = direction[axis];
    if (Math.abs(change) < 1e-6) {
      if (start < low || start > high) return null;
      continue;
    }
    const atLow = (low - start) / change, atHigh = (high - start) / change;
    enter = Math.max(enter, Math.min(atLow, atHigh));
    exit = Math.min(exit, Math.max(atLow, atHigh));
    if (enter > exit) return null;
  }
  return guard.map((value, axis) => value + direction[axis] * enter);
}

function drawTrainingTarget(contact) {
  const [back, front] = dummy.forward, [base, top] = dummy.up;
  const [left, upper] = canvasPoint([front, top]), [right, lower] = canvasPoint([back, base]);
  const middle = (back + front) / 2, ink = contact ? "#15756b" : "#637c75";
  context.fillStyle = contact ? "#a8ddd4" : "#e2eae5";
  context.fillRect(left, upper, right - left, lower - upper);
  context.strokeStyle = ink;
  context.lineWidth = 1.6;
  context.strokeRect(left, upper, right - left, lower - upper);
  dot([middle, 1.65], .11 * cameraScale(), ink, "#e2eae5");
  line([[back,base],[back+.05,0]], ink, 2.5);
  line([[front,base],[front-.05,0]], ink, 2.5);
  context.save();
  context.fillStyle = ink;
  context.textAlign = "center";
  context.fillText("训练靶 · 示意", ...canvasPoint([middle,-.25]));
  context.restore();
}

function drawEffect(clip, tick, mark) {
  if (!controls.effects.checked) return;
  if (clip.id === "parry" && tick >= 2 && tick < 12) {
    line([mark.near.wrist, mark.tip], "#9de2d1", 12);
  } else if (clip.id === "air" && tick >= 6 && tick < 10) {
    const trail = Array.from({length:7}, (_, index) =>
      skeleton(sample(clip, Math.max(4, tick - (6 - index) * .55))).tip);
    line(trail, "#9de2d1", 4);
  } else if (clip.id === "counter" && tick >= 5 && tick < 6) {
    line([mark.guard, [mark.tip[0] + .27, mark.tip[1]]], "#9de2d1", 10);
  }
}

function draw() {
  const tick = Math.min(frame, active.duration);
  const lineItem = active.keys.findLast(([time]) => time <= tick);
  const windowAtTick = active.windows.find(([from,to]) => from <= tick && tick < to);
  const mark = skeleton(sample(active, tick));
  const showTarget = active.id === "air" && controls.target.checked;
  const contact = showTarget && windowAtTick ? targetContact(mark) : null;
  context.clearRect(0, 0, canvas.width, canvas.height);
  context.fillStyle = "#f0f5ee";
  context.fillRect(0, floor, canvas.width, canvas.height - floor);
  context.fillStyle = "#c2d3c8";
  context.fillRect(0, floor, canvas.width, 2);
  const scale = cameraScale();
  for (let x = origin % (scale / 2); x < canvas.width; x += scale / 2) context.fillRect(x, floor + 5, 1, 8);
  context.fillStyle = "#41645a";
  context.font = "15px system-ui, sans-serif";
  context.fillText("← 进攻方向", 20, floor + 37);
  if (showTarget) drawTrainingTarget(contact);
  drawEffect(active, tick, mark);
  drawLimb(mark.far, mark.hip, colors.far, 4);
  line([mark.hip, mark.shoulder, mark.head], colors.body, 6);
  drawLimb(mark.near, mark.hip, colors.near, 5);
  drawSword(mark);
  if (contact) dot(contact, 5.5, "#15756b", "#e4fff6");
  dot(mark.hip, 4, colors.body, "#fff");
  dot(mark.head, rig.headRadius * scale, colors.body, "#fcfdfb");
  const face = [Math.cos(mark.lean), -Math.sin(mark.lean)];
  line([.07,.155].map(offset => mark.head.map((coordinate, axis) => coordinate + face[axis] * offset)), colors.body, 3);
  byId("pose").textContent = active.label + " · " + lineItem[2] + (lineItem[3] ? " ◇" : "");
  byId("clock").textContent = Math.floor(tick) + " / " + active.duration + " · "
    + (tick / tickRate).toFixed(2) + " 秒" + (windowAtTick ? " · " + windowAtTick[2] : "")
    + (contact ? " · 靶身接触（示意）" : "");
  controls.seek.value = Math.floor(tick);
  controls.seek.setAttribute("aria-valuetext", byId("clock").textContent);
  canvas.poseObserver?.(active, tick, mark, windowAtTick);
}

function setPlaying(value) {
  playing = value;
  previousTime = null;
  controls.play.textContent = value ? "暂停" : frame >= active.duration ? "重播" : "播放";
}

function seek(value) {
  frame = clamp(value, 0, active.duration);
  setPlaying(false);
  draw();
}

function chooseClip(clip) {
  active = clip;
  frame = 0;
  setPlaying(playing);
  controls.seek.max = clip.duration;
  byId("target-option").hidden = clip.id !== "air";
  byId("detail").textContent = clip.note;
  for (const button of byId("modes").children) button.setAttribute("aria-pressed", String(button.dataset.clip === clip.id));
  byId("keys").replaceChildren(...clip.keys.map(([time,,label,renderKey]) => {
    const button = document.createElement("button");
    button.type = "button";
    button.textContent = (renderKey ? "◇ " : "") + label;
    if (renderKey) button.className = "render-key";
    button.addEventListener("click", () => seek(time));
    return button;
  }));
  draw();
}

for (const clip of clips) {
  const button = document.createElement("button");
  button.type = "button";
  button.dataset.clip = clip.id;
  button.textContent = clip.label;
  button.addEventListener("click", () => chooseClip(clip));
  byId("modes").append(button);
}
controls.play.addEventListener("click", () => {
  if (!playing && frame >= active.duration) frame = 0;
  setPlaying(!playing);
  draw();
});
controls.seek.addEventListener("input", () => seek(Number(controls.seek.value)));
controls.effects.addEventListener("change", draw);
controls.target.addEventListener("change", draw);
byId("back").addEventListener("click", () => seek(Math.ceil(frame) - 1));
byId("next").addEventListener("click", () => seek(Math.floor(frame) + 1));
chooseClip(active);

function animate(now) {
  if (playing) {
    if (previousTime !== null) frame += Math.min(60, now - previousTime) * tickRate / 1000 * Number(controls.speed.value);
    previousTime = now;
    if (frame >= active.duration && active.terminal) {
      seek(active.duration);
    } else {
      if (frame >= active.duration + 24) frame %= active.duration + 24;
      draw();
    }
  }
  requestAnimationFrame(animate);
}
requestAnimationFrame(animate);
