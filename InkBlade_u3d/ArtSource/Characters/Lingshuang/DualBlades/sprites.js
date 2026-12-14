"use strict";

const dualBladesSprites = {
  schema: "inkblade/dualblades-sprites/1",
  status: "approved",
  approvedDate: "2026-12-10",
  pixelsPerUnit: 193,
  canvasPx: [1024,896],
  pivotTopLeftPx: [520,760],
  tickRate: 60,
  sourceRig: "../../../Weapons/DualBlades/dualblades-rig-data.js",
  playback: {
    right: [[0,"ready"],[2,"right-load"],[5,"right-cut"],[9,"right-link"]],
    left: [[0,"right-link"],[4,"left-cut"],[8,"left-link"]],
    cross: [[0,"left-link"],[2,"cross-load"],[5,"cross-cut"],[11,"cross-link"]],
    spin: [[0,"cross-link"],[5,"spin-open"],[7,"spin-back"],[9,"spin-turn"],[13,"spin-link"]],
    thrust: [[0,"spin-link"],[4,"thrust-step"],[8,"thrust-point"],[12,"thrust-follow"],[18,"ready"]],
  },
  frames: {
    "ready": {"file":"Frames/ready.png","clip":"right","tick":0,"support":"right","sole":[420,764],"tips":{"right":[386,448],"left":[335,492]},"label":"双刃起势"},
    "right-load": {"file":"Frames/right-load.png","clip":"right","tick":2,"support":"left","sole":[552,755],"tips":{"right":[704,393],"left":[354,518]},"label":"右手引刃"},
    "right-cut": {"file":"Frames/right-cut.png","clip":"right","tick":5,"support":"right","sole":[401,765],"tips":{"right":[396,566],"left":[284,535]},"label":"右手出刃"},
    "right-link": {"file":"Frames/right-link.png","clip":"right","tick":12,"support":"right","sole":[382,764],"tips":{"right":[396,537],"left":[435,369]},"label":"右斩转左斩"},
    "left-cut": {"file":"Frames/left-cut.png","clip":"left","tick":4,"support":"right","sole":[401,763],"tips":{"right":[401,535],"left":[300,500]},"label":"左手出刃"},
    "left-link": {"file":"Frames/left-link.png","clip":"left","tick":10,"support":"right","sole":[418,764],"tips":{"right":[478,405],"left":[339,515]},"label":"左斩接双斩"},
    "cross-load": {"file":"Frames/cross-load.png","clip":"cross","tick":2,"support":"left","sole":[546,755],"tips":{"right":[448,351],"left":[391,575]},"label":"双刃引势"},
    "cross-cut": {"file":"Frames/cross-cut.png","clip":"cross","tick":5,"support":"right","sole":[394,764],"tips":{"right":[353,532],"left":[341,455]},"label":"双刃在身前交叉"},
    "cross-link": {"file":"Frames/cross-link.png","clip":"cross","tick":14,"support":"right","sole":[468,764],"tips":{"right":[435,535],"left":[336,429]},"label":"双斩接旋身"},
    "spin-open": {"file":"Frames/spin-open.png","clip":"spin","tick":5,"support":"right","sole":[484,766],"tips":{"right":[722,528],"left":[276,454]},"label":"双刃展臂起旋"},
    "spin-back": {"file":"Frames/spin-back.png","clip":"spin","tick":7,"support":"right","sole":[535,765],"tips":{"right":[569,414],"left":[695,467]},"label":"右脚作轴转身"},
    "spin-turn": {"file":"Frames/spin-turn.png","clip":"spin","tick":9,"support":"right","sole":[520,761],"tips":{"right":[312,498],"left":[724,456]},"label":"旋身回正"},
    "spin-link": {"file":"Frames/spin-link.png","clip":"spin","tick":16,"support":"left","sole":[411,757],"tips":{"right":[429,545],"left":[320,455]},"label":"旋斩接穿刺"},
    "thrust-step": {"file":"Frames/thrust-step.png","clip":"thrust","tick":5,"support":"left","sole":[593,757],"tips":{"right":[173,468],"left":[677,437]},"label":"跨步引刃"},
    "thrust-point": {"file":"Frames/thrust-point.png","clip":"thrust","tick":8,"support":"right","sole":[435,764],"tips":{"right":[233,504],"left":[643,576]},"label":"右刃前刺"},
    "thrust-follow": {"file":"Frames/thrust-follow.png","clip":"thrust","tick":15,"support":"right","sole":[436,764],"tips":{"right":[395,552],"left":[644,552]},"label":"穿刺收刃"},
  },
  projectile: {"file":"Effects/thrust-sword-qi.png","clip":"thrust","emit":8,"hand":"right","travelTicks":12,"travelUnits":1.28,"widthUnits":1.08,"nose":[0.0123,0.5647]}
};
