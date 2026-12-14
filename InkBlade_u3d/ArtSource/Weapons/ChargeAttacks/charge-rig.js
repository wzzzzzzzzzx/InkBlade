"use strict";

// Visual units and release ticks. The charge thresholds come from P3-02.
const chargeRig = (() => {
  const {clamp,sample,solve,bendJoint} = dualBladesMotion;
  const {rig} = dualBladesRig;
  const heavy = (body,feet,grip)=>({body,feet,grip});
  const light = (body,feet,right,left)=>({body,feet,right,left});
  const baseFeet = [.24,0,.17,-.29,0,-.17];
  const broadsword = {
    name:"大刀", title:"身周旋风斩", thresholds:[36,72,108], armor:[2,3,4],
    effectScales:[.72,1.02,1.39], sweepDegrees:[155,265,360], releaseTicks:32, active:[6,21],
    prep:[[0,"heavy-ready","持刀"],[7,"heavy-charge","沉髋蓄力"]],
    keys:[[0,"heavy-charge","蓄势"],[4,"heavy-wind","引刀"],[8,"heavy-sweep","身前横扫"],
      [12,"heavy-back","转身扫过侧后"],[16,"heavy-open","回旋展开"],[20,"heavy-settle","落脚卸力"],
      [25,"heavy-recover","收稳"],[32,"heavy-recover","释放结束"]],
    poses:{
      "heavy-ready": heavy([0,1.01,8,7],baseFeet,[.25,-.30,.10,0,7]),
      "heavy-charge":heavy([-.06,.89,10,-30],baseFeet,[-.12,-.32,.17,177,-13]),
      "heavy-wind":  heavy([.01,.92,13,5],baseFeet,[.07,-.28,.18,112,10]),
      "heavy-sweep": heavy([.14,.93,15,57],[.24,0,.17,-.21,.06,-.26],[.31,-.25,.07,-55,-4]),
      "heavy-back":  heavy([.20,.96,11,172],[.24,0,.17,.24,.10,-.26],[.32,-.22,.03,-4,7]),
      "heavy-open":  heavy([.24,.96,10,272],[.24,0,.17,.50,.12,.43],[.35,-.26,.02,-35,13]),
      "heavy-settle":heavy([.18,.92,12,352],[.24,0,.17,.27,0,.39],[.32,-.27,.05,-3,7]),
      "heavy-recover":heavy([.12,1.01,8,367],[.24,0,.17,.27,0,.39],[.25,-.30,.10,0,7]),
    },
  };
  const ready = dualBladesRig.poses.ready;
  const dashEnd = 1.10;
  const landed = [1.34,0,.17,.81,0,-.17];
  const dualblades = {
    name:"双刃", title:"突进斩", thresholds:[24,48,72], armor:[1,1,2],
    extraDash:[0,.54,1.10], effectScales:[.80,1.07,1.35], releaseTicks:28, followTicks:6, active:[7,15],
    prep:[[0,"light-ready","持刀"],[6,"light-charge","压低重心"]],
    keys:[[0,"light-charge","蓄势"],[3,"light-drive","后脚蹬地"],[6,"light-flight","离地突进"],
      [9,"light-cut","右刃出招"],[12,"light-land","前脚落地"],[16,"light-check","制动收刀"],
      [22,"light-ready-end","回稳"],[28,"light-ready-end","释放结束"]],
    poses:{
      "light-ready":ready,
      "light-charge":light([-.03,.90,13,-11],baseFeet,[-.14,-.22,.17,124,6,12],[.14,-.26,-.12,-15,7,-18]),
      "light-drive":light([.08,.94,24,5],[.24,.08,.17,-.29,0,-.17],[-.05,-.19,.19,101,12,12],[.23,-.20,-.13,-4,10,-15]),
      "light-flight":light([.49,1.04,31,9],[.66,.20,.19,.12,.095,-.17],[.07,-.14,.16,75,14,10],[.24,-.25,-.12,-22,-6,-16]),
      "light-cut":light([.86,.96,33,13],[1.21,.065,.19,.40,.155,-.18],[.46,-.17,.10,-8,2,10],[-.09,-.23,-.16,152,9,-13]),
      "light-land":light([1.08,.91,25,11],[1.34,0,.17,.67,.17,-.17],[.43,-.25,.085,-25,-14,12],[.03,-.23,-.14,120,14,-12]),
      "light-check":light([1.20,.97,15,8],landed,[.16,-.31,.12,-1,-28,10],[.12,-.25,-.12,-18,12,-14]),
      // On level three this is the approved combo ready pose at the dash destination.
      "light-ready-end":light([dashEnd,...ready.body.slice(1)],landed,ready.right,ready.left),
    },
  };
  const weapons = {broadsword,dualblades};
  const rad = angle=>angle*Math.PI/180;
  const add = (a,b)=>a.map((value,index)=>value+b[index]);
  const scale = (v,s)=>v.map(value=>value*s);
  const length = (a,b)=>Math.hypot(...a.map((value,index)=>value-b[index]));
  const ease = phase=>phase*phase*(3-2*phase);

  function heavySkeleton({body,feet,grip}) {
    const [root,height,leanAngle,yawAngle] = body, yaw = rad(yawAngle), lean = rad(leanAngle);
    const forward = [Math.cos(yaw),0,Math.sin(yaw)], across = [-Math.sin(yaw),0,Math.cos(yaw)];
    const hip = [root,height,0], axis = [forward[0]*Math.sin(lean),Math.cos(lean),forward[2]*Math.sin(lean)];
    const shoulder = add(hip,scale(axis,rig.torso)), head = add(shoulder,scale(axis,rig.headOffset));
    const [reach,lift,spread,yawOffset,pitchAngle] = grip, heading = yaw+rad(yawOffset), pitch = rad(pitchAngle);
    const bladeAxis = [Math.cos(heading)*Math.cos(pitch),Math.sin(pitch),Math.sin(heading)*Math.cos(pitch)];
    const edgeAxis = [Math.cos(heading)*Math.sin(pitch),-Math.cos(pitch),Math.sin(heading)*Math.sin(pitch)];
    const center = add(add(add(shoulder,scale(forward,reach)),scale(across,spread)),[0,lift,0]);
    const point = ([along,edge])=>add(add(center,scale(bladeAxis,along)),scale(edgeAxis,edge));
    const spine = [[.18,-.048],[.43,-.061],[.85,-.059],[1.13,-.04],[1.25,.053]].map(point);
    const bevel = [[.18,.064],[.57,.079],[1.02,.102],[1.15,.095],[1.25,.053]].map(point);
    const blade = {spine,bevel,tip:bevel.at(-1),pommel:point([-.24,0]),guard:point([.16,0]),
      guardCross:[point([.16,-.091]),point([.16,.097])]};
    const limb = (direction,index,gripOffset) => {
      const upper = add(shoulder,scale(across,direction*.155)), socket = add(hip,scale(across,direction*.085));
      const foot = feet.slice(index,index+3), ankle = add(foot,[0,rig.ankleHeight,0]);
      const wrist = point([gripOffset,0]);
      return {upper,socket,wrist,foot,ankle,toe:add(foot,scale(forward,.125)),heel:add(foot,scale(forward,-.08)),
        knee:bendJoint(socket,ankle,rig.thigh,rig.shin,forward),
        elbow:bendJoint(upper,wrist,rig.upperArm,rig.forearm,add(scale(across,direction),[0,-1,0])),
        grounded:foot[1]<=.00001,reach:length(upper,wrist)};
    };
    return {hip,shoulder,head,forward,yawDegrees:yawAngle,right:limb(1,0,.064),left:limb(-1,3,-.133),blade};
  }

  function frame(id,tier,phase,tick) {
    const weapon = weapons[id];
    const pose = phase==="follow"?sample(dualBladesRig.clips[0],tick):
      sample({keys:phase==="charge"?weapon.prep:weapon.keys},tick,weapon.poses);
    if(id==="broadsword")return heavySkeleton(pose);
    // Extra travel takes place while both feet are airborne. Grounded
    // footsteps on either side of this interval retain their world positions.
    const travel = phase==="follow"?dashEnd+weapon.extraDash[tier-1]:
      phase==="release"?weapon.extraDash[tier-1]*ease(clamp((tick-4.5)/6.5,0,1)):0;
    return solve({...pose,body:[pose.body[0]+travel,...pose.body.slice(1)],feet:pose.feet.map((value,index)=>
      index%3===0?value+travel:value)});
  }

  return {weapons,frame,tickRate:60};
})();
