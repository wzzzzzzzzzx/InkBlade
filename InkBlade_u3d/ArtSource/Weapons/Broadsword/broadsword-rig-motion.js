"use strict";

const broadswordMotion = (() => {
  const {rig, weapon, poses, fields} = broadswordRig;
  const radians = degrees => degrees * Math.PI / 180;
  const clamp = (value, min, max) => Math.min(max, Math.max(min, value));
  const lerp = (from, to, fraction) => from + (to - from) * fraction;
  const tangent = (before, after) => before * after > 0 ? 2 * before * after / (before + after) : 0;
  const duration = clip => clip.phases.reduce((sum, length) => sum + length, 0);

  function keyAt(clip, tick) {
    return clip.keys.findLastIndex(([keyTick]) => keyTick <= tick);
  }

  function sample(clip, tick) {
    const index = Math.max(0, keyAt(clip, tick));
    const [start, fromKey] = clip.keys[index];
    const next = clip.keys[index + 1];
    if (!next || tick <= start) return poses[fromKey];
    const [end, toKey] = next;
    const previous = clip.keys[index - 1], following = clip.keys[index + 2];
    const span = end - start, u = (tick - start) / span, squared = u ** 2, cubed = u ** 3;
    return Object.fromEntries(Object.keys(fields).map(field => [field, poses[fromKey][field].map((from, axis) => {
      const to = poses[toKey][field][axis], slope = (to - from) / span;
      const enter = previous ? tangent((from - poses[previous[1]][field][axis]) / (start - previous[0]), slope) : 0;
      const exit = following ? tangent(slope, (poses[following[1]][field][axis] - to) / (following[0] - end)) : 0;
      return (2 * cubed - 3 * squared + 1) * from + (cubed - 2 * squared + u) * span * enter
        + (-2 * cubed + 3 * squared) * to + (cubed - squared) * span * exit;
    })]));
  }

  function hinge(from, to, first, second, bend) {
    const [dx,dy] = to.map((value, axis) => value - from[axis]);
    const distance = clamp(Math.hypot(dx,dy), Math.abs(first - second) + .0001, first + second - .0001);
    const cosine = (first ** 2 + distance ** 2 - second ** 2) / (2 * first * distance);
    const heading = Math.atan2(dy,dx) + bend * Math.acos(clamp(cosine,-1,1));
    return [from[0] + Math.cos(heading) * first, from[1] + Math.sin(heading) * first];
  }

  function skeleton(clip, tick) {
    const {body,feet,grip} = sample(clip,tick);
    const [root, height, leanDegrees, twist] = body;
    const hip = [root,height], lean = radians(leanDegrees);
    const axial = [Math.sin(lean),Math.cos(lean)];
    const shoulder = axial.map((axis,index) => hip[index] + axis * rig.torso);
    const head = axial.map((axis,index) => shoulder[index] + axis * rig.headOffset);
    const [offset, lift, degrees, projection, pin] = grip;
    const angle = radians(degrees), heading = [Math.cos(angle),Math.sin(angle)];
    const sideways = [-heading[1],heading[0]];
    const weaponOffset = ([along, across]) => heading.map((axis,index) =>
      axis * along * projection + sideways[index] * across);
    const bladeOffsets = weapon.edge.map(weaponOffset);
    const lowest = bladeOffsets.reduce((low, point) => point[1] < low[1] ? point : low);
    const freeGrip = [shoulder[0] + offset, shoulder[1] + lift];
    const gripAt = clip.impact && pin > 0
      ? [lerp(freeGrip[0],clip.impact.forward - lowest[0],pin), lerp(freeGrip[1],-lowest[1],pin)]
      : freeGrip;
    gripAt[1] = Math.max(gripAt[1],-lowest[1]);
    const at = local => local.map((value,index) => value + gripAt[index]);
    const nearWrist = at(weaponOffset([weapon.sockets.near,0]));
    const farWrist = at(weaponOffset([weapon.sockets.far,0]));

    const limb = (index, side, wrist) => {
      const [foot, footLift] = feet.slice(index,index+2);
      const footAt = [foot,footLift];
      const ankle = [foot - .018,footLift + rig.ankleHeight];
      const upper = [shoulder[0] + twist * side, shoulder[1] + side * .023];
      const heel = [foot - .086,footLift], toe = [foot + .13,footLift];
      return {upper,wrist,footAt,ankle,heel,toe,
        knee:hinge(hip,ankle,rig.thigh,rig.shin,1),
        elbow:hinge(upper,wrist,rig.upperArm,rig.forearm,side === 1 ? -1 : 1)};
    };
    return {
      hip, shoulder, head, near:limb(0,1,nearWrist), far:limb(2,-1,farWrist),
      blade:bladeOffsets.map(at), handle:weapon.handle.map(along => at(weaponOffset([along,0]))),
      guard:[-.09,.09].map(across => at(weaponOffset([weapon.handle[1],across]))),
      tip:at(bladeOffsets[4]), heel:at(lowest), projectedGripSpan:(weapon.sockets.near - weapon.sockets.far) * Math.abs(projection)
    };
  }

  return {duration,keyAt,sample,skeleton,clamp};
})();
