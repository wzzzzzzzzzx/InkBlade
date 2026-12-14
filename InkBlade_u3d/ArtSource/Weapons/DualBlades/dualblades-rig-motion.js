"use strict";

const dualBladesMotion = (() => {
  const {rig,weapon,poses} = dualBladesRig;
  const radians = degrees => degrees*Math.PI/180;
  const clamp = (value,min,max) => Math.max(min,Math.min(max,value));
  const add = (origin,delta) => origin.map((value,axis)=>value+delta[axis]);
  const subtract = (end,start) => end.map((value,axis)=>value-start[axis]);
  const multiply = (vector,amount) => vector.map(value=>value*amount);
  const dot = (first,second) => first.reduce((sum,value,axis)=>sum+value*second[axis],0);
  const length = vector => Math.hypot(...vector);
  const unit = vector => multiply(vector,1/length(vector));
  const tangent = (first,second) => first*second>0 ? (2*first*second)/(first+second) : 0;
  const duration = clip => clip.phases.reduce((sum,phase)=>sum+phase,0);
  const keyAt = (clip,tick) => Math.max(0,clip.keys.findLastIndex(key=>key[0]<=tick));

  function sample(clip,tick,library=poses) {
    const index = keyAt(clip,tick);
    const [start,beforeName] = clip.keys[index], next = clip.keys[index+1];
    if (!next || tick<=start) return library[beforeName];
    const [end,afterName] = next, span = end-start;
    const previous = clip.keys[index-1], following = clip.keys[index+2];
    const ratio = (tick-start)/span, squared = ratio**2, cubed = ratio**3;
    return Object.fromEntries(Object.keys(library[beforeName]).map(field=>[field,library[beforeName][field].map((from,axis)=>{
      const to = library[afterName][field][axis], slope = (to-from)/span;
      const entering = previous ? tangent((from-library[previous[1]][field][axis])/(start-previous[0]),slope) : 0;
      const leaving = following ? tangent(slope,(library[following[1]][field][axis]-to)/(following[0]-end)) : 0;
      return (2*cubed-3*squared+1)*from+(cubed-2*squared+ratio)*span*entering
        +(-2*cubed+3*squared)*to+(cubed-squared)*span*leaving;
    })]));
  }

  function bendJoint(start,end,proximal,distal,bend) {
    const offset = subtract(end,start), axis = unit(offset);
    const distance = clamp(length(offset),Math.abs(proximal-distal)+.00001,proximal+distal-.00001);
    const along = (proximal**2-distal**2+distance**2)/(2*distance);
    const aside = Math.sqrt(Math.max(0,proximal**2-along**2));
    const reject = vector=>subtract(vector,multiply(axis,dot(vector,axis)));
    let bias = reject(bend);
    if (length(bias)<.0001) bias = reject(Math.abs(axis[1])<.8 ? [0,-1,0] : [1,0,0]);
    return add(add(start,multiply(axis,along)),multiply(unit(bias),aside));
  }

  function blade(wrist,bodyYaw,localAngles) {
    const [yawOffset,pitchDegrees,rollDegrees] = localAngles.map(radians);
    const heading = bodyYaw+yawOffset;
    const horizontal = [Math.cos(heading),0,Math.sin(heading)];
    const axis = [horizontal[0]*Math.cos(pitchDegrees),Math.sin(pitchDegrees),horizontal[2]*Math.cos(pitchDegrees)];
    const down = [horizontal[0]*Math.sin(pitchDegrees),-Math.cos(pitchDegrees),horizontal[2]*Math.sin(pitchDegrees)];
    const lateral = [-horizontal[2],0,horizontal[0]];
    const cuttingSide = add(multiply(down,Math.cos(rollDegrees)),multiply(lateral,Math.sin(rollDegrees)));
    const position = ([along,across])=>add(add(wrist,multiply(axis,along)),multiply(cuttingSide,across));
    const bevel = weapon.bevel.map(position), spine = weapon.spine.map(position);
    return {pommel:position([weapon.pommel,0]), guard:position([weapon.guard,0]),
      guardCross:[position([weapon.guard,-.045]),position([weapon.guard,.045])],
      grip:wrist, tip:bevel.at(-1), axis, cuttingSide, bevel, spine};
  }

  function skeleton(clip,tick,library=poses) {
    return solve(sample(clip,tick,library));
  }

  function solve(pose) {
    const [root,hipUp,leanDegrees,yawDegrees] = pose.body;
    const yaw = radians(yawDegrees), lean = radians(leanDegrees);
    const forward = [Math.cos(yaw),0,Math.sin(yaw)], rightward = [-Math.sin(yaw),0,Math.cos(yaw)];
    const axial = add(multiply(forward,Math.sin(lean)),[0,Math.cos(lean),0]);
    const hip = [root,hipUp,0], shoulder = add(hip,multiply(axial,rig.torso));
    const head = add(shoulder,multiply(axial,rig.headOffset));
    const side = (id,direction,index) => {
      const upper = add(shoulder,multiply(rightward,direction*rig.shoulderWidth/2));
      const socket = add(hip,multiply(rightward,direction*rig.hipWidth/2));
      const [reach,raise,spread,...bladeAngles] = pose[id];
      const wrist = add(add(add(upper,multiply(forward,reach)),multiply(rightward,spread)),[0,raise,0]);
      const foot = pose.feet.slice(index,index+3), ankle = add(foot,[0,rig.ankleHeight,0]);
      const toe = add(foot,multiply(forward,.125)), heel = add(foot,multiply(forward,-.079));
      const elbowBend = add(multiply(rightward,.68*direction),[0,-1,0]);
      return {upper,socket,wrist,elbow:bendJoint(upper,wrist,rig.upperArm,rig.forearm,elbowBend),
        foot,ankle,toe,heel,knee:bendJoint(socket,ankle,rig.thigh,rig.shin,forward),
        blade:blade(wrist,yaw,bladeAngles),grounded:foot[1]<=.00001};
    };
    return {hip,shoulder,head,forward,yawDegrees,right:side("right",1,0),left:side("left",-1,3)};
  }

  return {duration,keyAt,sample,skeleton,solve,bendJoint,clamp};
})();
