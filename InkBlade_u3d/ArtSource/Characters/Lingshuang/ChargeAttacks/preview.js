"use strict";

const chargePreview = (() => {
  const ids = ["stages","art","rig","character","weapons","tiers","pose","clock","seek","meter","play","back",
    "next","speed","effects","guides","plain","loop","marks","state"];
  const ui = Object.fromEntries(ids.map(id=>[id,document.getElementById(id)]));
  const rig = ui.rig.getContext("2d"), art = ui.character.getContext("2d");
  const {weapons,frame,tickRate} = chargeRig, {clamp} = dualBladesMotion;
  const rigOnly = new URLSearchParams(location.search).has("rig");
  const artData = typeof chargeSprites==="undefined"?null:chargeSprites;
  const width = 920, height = 360, floor = 319, pixels = 139, origin = 588;
  const images = new Map();
  const background = "../../../../Assets/Sprites/SpriteImportLab/BambooMoon.png";
  let id = "broadsword", tier = 3, tick = 0, playing = false, last = null, request = 0;
  let artStatus = rigOnly?"":"正在载入角色图和特效…", loaded = false;
  ui.art.hidden = rigOnly;
  ui.stages.dataset.rig = String(rigOnly);
  ui.plain.parentElement.hidden = rigOnly;

  const project = ([f,y,d])=>[origin-(f-.22*d)*pixels,floor-(y-.08*d)*pixels];
  const seconds = ticks=>(ticks/tickRate).toFixed(2);

  function timeline(time=tick) {
    const weapon = weapons[id], hold = weapon.thresholds[tier-1];
    const releaseEnd = hold+weapon.releaseTicks;
    const total = releaseEnd+(tier===3?(weapon.followTicks??0):0);
    const phase = time<hold?"charge":time<releaseEnd||releaseEnd===total?"release":"follow";
    const local = time-(phase==="charge"?0:phase==="release"?hold:releaseEnd);
    const reached = weapon.thresholds.filter(value=>time>=value&&value<=hold).length;
    return {weapon,hold,releaseEnd,total,phase,local,reached};
  }

  function stroke(ctx,points,color,weight) {
    if(points.length<2)return;
    ctx.beginPath();
    ctx.moveTo(...points[0]);
    for(const point of points.slice(1))ctx.lineTo(...point);
    ctx.lineCap=ctx.lineJoin="round";
    ctx.strokeStyle=color;
    ctx.lineWidth=weight;
    ctx.stroke();
  }

  function dot(ctx,[x,y],radius,fill,edge) {
    ctx.beginPath();
    ctx.arc(x,y,radius,0,2*Math.PI);
    ctx.fillStyle=fill;
    ctx.fill();
    if(edge){
      ctx.strokeStyle=edge;
      ctx.lineWidth=1.6;
      ctx.stroke();
    }
  }

  function renderBlade(blade,grip) {
    const outline = [...blade.spine,...blade.bevel.slice().reverse()].map(project);
    rig.beginPath();
    rig.moveTo(...outline[0]);
    for(const point of outline.slice(1))rig.lineTo(...point);
    rig.closePath();
    rig.fillStyle="#476365";
    rig.fill();
    stroke(rig,blade.bevel.map(project),"#a5e3ce",3.3);
    stroke(rig,[blade.pommel,blade.guard].map(project),grip??"#354b49",4.7);
    stroke(rig,blade.guardCross.map(project),"#354b49",2.8);
  }

  function renderRig(mark) {
    stroke(rig,[mark.hip,mark.shoulder,mark.head].map(project),"#31564c",4.3);
    stroke(rig,[mark.left.upper,mark.right.upper].map(project),"#31564c",3.3);
    const inks = {right:"#a97524",left:"#a14979"};
    const ordered = ["left","right"].sort((a,b)=>mark[a].wrist[2]-mark[b].wrist[2]);
    for(const hand of ordered){
      const {socket,knee,ankle,heel,toe,upper,elbow,wrist,grounded,blade} = mark[hand], ink = inks[hand];
      stroke(rig,[socket,knee,ankle,heel,toe,ankle].map(project),ink,3.7);
      stroke(rig,[upper,elbow,wrist].map(project),ink,3.7);
      if(blade)renderBlade(blade,ink);
      for(const joint of [knee,elbow])dot(rig,project(joint),3.3,"#fcfdf9",ink);
      if(grounded)dot(rig,project(heel),5,"#ffffff",ink);
    }
    if(mark.blade)renderBlade(mark.blade);
    for(const hand of ordered)dot(rig,project(mark[hand].wrist),3.1,inks[hand]);
    dot(rig,project(mark.head),15,"#f8faf6","#31564c");
    const face = [.075,.163].map(length=>mark.head.map((value,axis)=>value+mark.forward[axis]*length));
    stroke(rig,face.map(project),"#31564c",2.5);
  }

  function ground(ctx,light) {
    ctx.fillStyle=light?"#f9fcf8":"#172f32";
    ctx.fillRect(0,0,width,height);
    ctx.fillStyle=light?"#e5efe6":"#274247";
    ctx.fillRect(0,floor,width,height-floor);
    ctx.fillStyle=light?"#bbd2c6":"#577876";
    ctx.fillRect(0,floor,width,1);
  }

  function setBackground() {
    const texture = images.get(background);
    if(!texture||ui.plain.checked){ground(art,false);return;}
    const ratio = Math.max(width/texture.width,height/texture.height);
    art.drawImage(texture,(width-ratio*texture.width)/2,(height-ratio*texture.height)/2,
      ratio*texture.width,ratio*texture.height);
    art.fillStyle="#1528253c";
    art.fillRect(0,0,width,height);
  }

  function circlePath(center,radius,angle,progress) {
    const start = -.70, span = angle*Math.PI/180*progress;
    return Array.from({length:49},(_,index)=>{
      const theta = start+span*index/48;
      return [center[0]+Math.cos(theta)*radius,center[1],Math.sin(theta)*radius];
    });
  }

  function footprint(ctx,state) {
    if(!ui.guides.checked)return;
    ctx.font="13px system-ui,sans-serif";
    ctx.fillStyle="#54756a";
    if(id==="broadsword"){
      const inset = [134,137], radial = 49*state.weapon.effectScales[tier-1];
      ctx.fillText("旋斩覆盖 · 俯视",68,37);
      ctx.strokeStyle="#c3d9cd";
      ctx.beginPath();
      ctx.arc(...inset,74,0,Math.PI*2);
      ctx.stroke();
      const trace=circlePath([0,0,0],radial,state.weapon.sweepDegrees[tier-1],1)
        .map(([x,,y])=>[inset[0]-x,inset[1]+y]);
      stroke(ctx,trace,"#449c88",6);
      dot(ctx,inset,4,"#3b6b60");
      return;
    }
    const start = project([0,0,0]), end = project(frame(id,tier,"release",state.weapon.releaseTicks).hip);
    const from = [start[0],floor+16], to = [end[0],floor+16];
    stroke(ctx,[from,to,[to[0]+8,to[1]-4]],"#509a86",2);
    stroke(ctx,[to,[to[0]+8,to[1]+4]],"#509a86",2);
    ctx.fillText("← 突进位移",end[0],floor+34);
  }

  function chooseSprite(state,mark) {
    const record = artData?.weapons[id];
    if(!record)return null;
    const [,,keyLabel] = currentKey(state);
    const [time,sprite] = record[state.phase].findLast(([at])=>at<=state.local);
    const {file,lift=0,support,grip,label=keyLabel} = artData.frames[sprite];
    const fileImage = images.get(file);
    const rootY = id==="dualblades"&&state.phase==="release"?
      Math.min(mark.left.foot[1],mark.right.foot[1]):0;
    const [px,py] = artData.pivot;
    const ratio = pixels/artData.pixelsPerUnit;
    const reference = support ? frame(id,tier,state.phase,time) : null;
    const anchored = reference?.[support].grounded&&mark[support].grounded;
    const focus = anchored ? reference.hip[0]+mark[support].foot[0]-reference[support].foot[0] : mark.hip[0];
    const [centerX,centerY] = project([focus,rootY-lift,0]);
    const left = centerX-px*ratio, top = centerY-py*ratio;
    return {fileImage,ratio,left,top,label,grip:grip?[left+grip[0]*ratio,top+grip[1]*ratio]:null};
  }

  function currentKey(state) {
    if(state.phase==="follow"){
      return [[0,"ready","接平 A · 起势"],[2,"right-load","接平 A · 引刃"],[5,"right-cut","接平 A · 出刃"]]
        .findLast(([at])=>at<=state.local);
    }
    return (state.phase==="charge"?state.weapon.prep:state.weapon.keys).findLast(([at])=>at<=state.local);
  }

  function effect(file,x,y,span,alpha,rotation=0) {
    const texture = images.get(file);
    if(!texture||alpha<=0)return;
    const h = span*texture.height/texture.width;
    art.save();
    art.globalAlpha=alpha;
    art.translate(x,y);
    art.rotate(rotation);
    art.globalCompositeOperation="screen";
    art.drawImage(texture,-span/2,-h/2,span,h);
    art.restore();
  }

  function wind(mark,state,front) {
    const {weapon,local} = state, [start,end] = weapon.active;
    if(local<start||local>end+5)return;
    const progress = clamp((local-start)/(end-start),0,1);
    const fade = clamp((end+5-local)/5,0,1);
    const radius = weapon.effectScales[tier-1]*(1.02+.30*progress);
    const [x,y] = project([mark.hip[0],1.015,front ? .06 : -.06]);
    const line = circlePath([mark.hip[0],1.015,0],radius,weapon.sweepDegrees[tier-1],progress);
    art.save();
    art.globalCompositeOperation="screen";
    art.globalAlpha=fade*(front ? .87 : .56);
    for(let i=1;i<line.length;i++){
      if((line[i][2]>=0)!==front)continue;
      const points = line.slice(i-1,i+1).map(([f,h,d])=>project([f,h+.18*d,d]));
      const weight = 2+7*i/line.length;
      art.shadowColor="#68e3f0";
      art.shadowBlur=10;
      stroke(art,points,"#6dbccc80",weight+4);
      art.shadowBlur=0;
      stroke(art,points,"#e5f6df",weight*.41);
    }
    art.restore();
    if(front&&progress>.20){
      art.save();
      art.beginPath();
      art.ellipse(x,y,pixels*radius*1.16,Math.max(21,52*radius),0,-.2,weapon.sweepDegrees[tier-1]*Math.PI/180-.2);
      art.lineTo(x,y);art.closePath();art.clip();
      effect(artData.effects.wind,x,y,pixels*radius*2.24,fade*.64);
      art.restore();
    }
  }

  function renderEffects(mark,state,front,sprite) {
    if(!artData||!ui.effects.checked)return;
    const {phase,local,weapon,reached} = state;
    if(front&&((phase==="charge"&&local>5)||(phase==="release"&&local<4))){
      const pulse = phase==="release" ? 1-local/4 : .78+.16*Math.cos(local*.24);
      const scale = .29+reached*.22+clamp(tick/weapon.thresholds[0],0,1)*.15;
      const hands = mark.left.wrist.map((value,axis)=>(value+mark.right.wrist[axis])/2);
      const [x,y] = sprite?.grip??project(hands);
      effect(artData.effects.aura,x,y,123*scale,pulse,tick*.008);
    }
    if(phase!=="release")return;
    if(id==="broadsword"){wind(mark,state,front);return;}
    if(local<4||local>18)return;
    const [x,y] = project(mark.hip);
    const fade = clamp((18-local)/5,0,1)*clamp((local-4)/3,0,1);
    const span = 177*weapon.effectScales[tier-1];
    if(front){
      effect(artData.effects.dash,x+span*.64,y+101,span*.83,fade*.71,-.035);
    } else {
      effect(artData.effects.dash,x+span*.78,y+49,span,fade*.93);
    }
  }

  function draw() {
    const state = timeline(), {weapon,phase,local,reached,total} = state;
    const mark = frame(id,tier,phase,local), [,,key] = currentKey(state);
    ground(rig,true);
    footprint(rig,state);
    renderRig(mark);
    if(!rigOnly){
      setBackground();
      const sprite = chooseSprite(state,mark);
      renderEffects(mark,state,false,sprite);
      if(sprite?.fileImage)art.drawImage(sprite.fileImage,sprite.left,sprite.top,
        sprite.fileImage.width*sprite.ratio,sprite.fileImage.height*sprite.ratio);
      renderEffects(mark,state,true,sprite);
      ui.state.textContent=loaded?"角色关键图 · "+(sprite?.label??key):artStatus;
    }
    const phaseLabel = phase==="charge"?(reached?["","一档","二档","三档"][reached]:"蓄力中"):
      phase==="release"?["","一档","二档","三档"][tier]+"释放":"三档命中后接平 A";
    const armor = reached?" · "+weapon.armor[reached-1]+" 层护甲":"";
    ui.pose.textContent=weapon.name+" · "+phaseLabel+" · "+key+armor;
    const at = Math.min(total,Math.floor(tick));
    ui.clock.textContent=at+" / "+total+" · "+seconds(tick)+" 秒";
    ui.seek.value=at;
    ui.play.textContent=playing?"暂停":tick>=total?"重播":"播放";
  }

  function seek(at) {
    playing=false;
    last=null;
    tick=clamp(at,0,timeline().total);
    draw();
  }

  function animate(now) {
    request=0;
    if(!playing)return;
    const limit=timeline().total;
    if(last!==null)tick+=Math.min(50,now-last)*tickRate/1000*Number(ui.speed.value);
    last=now;
    if(tick>=limit){
      if(ui.loop.checked)tick%=limit;
      else {seek(limit);return;}
    }
    draw();
    request=requestAnimationFrame(animate);
  }

  function play() {
    if(playing){seek(tick);return;}
    if(tick>=timeline().total)tick=0;
    playing=true;
    last=null;
    draw();
    if(!request)request=requestAnimationFrame(animate);
  }

  function menu() {
    const {weapon,hold,releaseEnd,total} = timeline();
    const mark = (at,label)=>{
      const btn=document.createElement("button");
      btn.type="button";
      btn.textContent=label;
      btn.dataset.tick=at;
      btn.addEventListener("click",()=>seek(at));
      return btn;
    };
    const controls=[mark(0,"持刀"),mark(weapon.prep[1][0],"蓄力持姿")];
    weapon.thresholds.filter(value=>value<hold).forEach((value,index)=>controls.push(mark(value,["达到一档","达到二档"][index])));
    for(const [offset,,label] of weapon.keys.slice(0,-1))controls.push(mark(hold+offset,offset===0?"松手释放":label));
    if(releaseEnd<total)controls.push(mark(releaseEnd,"接平 A"));
    ui.marks.replaceChildren(...controls);
    const blocks = [[hold,"蓄力"],[weapon.releaseTicks,"释放"],[total-releaseEnd,"接平 A"]];
    ui.meter.replaceChildren(...blocks.filter(([span])=>span>0).map(([span,label],index)=>{
      const part=document.createElement("span");
      part.style.flex=span;
      part.className=index?"release":"";
      part.textContent=(index===2?"平 A":label)+" "+span;
      return part;
    }));
    ui.seek.max=total;
    for(const button of ui.weapons.querySelectorAll("button"))button.setAttribute("aria-pressed",String(button.dataset.weapon===id));
    for(const button of ui.tiers.querySelectorAll("button"))button.setAttribute("aria-pressed",String(Number(button.dataset.tier)===tier));
    seek(0);
  }

  for(const button of ui.weapons.querySelectorAll("button"))button.addEventListener("click",()=>{id=button.dataset.weapon;menu();});
  for(const button of ui.tiers.querySelectorAll("button"))button.addEventListener("click",()=>{tier=Number(button.dataset.tier);menu();});
  ui.seek.addEventListener("input",()=>seek(Number(ui.seek.value)));
  ui.play.addEventListener("click",play);
  ui.back.addEventListener("click",()=>seek(Math.floor(tick)-1));
  ui.next.addEventListener("click",()=>seek(Math.floor(tick)+1));
  for(const input of [ui.guides,ui.plain,ui.effects])input.addEventListener("change",draw);
  if(rigOnly)document.querySelector("h1").textContent="蓄力攻击 · 大刀与双刃骨架";
  menu();
  if(!rigOnly&&artData){
    const files = new Set([background,...Object.values(artData.frames).map(item=>item.file),...Object.values(artData.effects)]);
    Promise.allSettled([...files].map(file=>new Promise((resolve,reject)=>{
      const img=new Image();
      img.onload=()=>{images.set(file,img);resolve();};
      img.onerror=()=>reject(new Error(file));
      img.src=file;
    }))).then(results=>{
      const failure=results.find(entry=>entry.status==="rejected");
      loaded=!failure;
      if(failure)artStatus="素材载入失败 · "+failure.reason.message;
      draw();
    });
  }
  return {timeline,seek,chooseSprite,images};
})();
