"use strict";

const chargeSprites = {
  schema: "inkblade/charge-sprites/1",
  status: "approved",
  approvedDate: "2026-12-14",
  canvas: [1024,896],
  pivot: [520,760],
  pixelsPerUnit: 193,
  effects: {"wind":"Effects/heavy-wind-fx.png","dash":"Effects/light-dash-fx.png","aura":"Effects/charge-aura-fx.png"},
  weapons: {
    broadsword: {
      charge: [[0,"heavy-ready"],[7,"heavy-charge"]],
      release: [[0,"heavy-charge"],[4,"heavy-wind"],[8,"heavy-sweep"],[12,"heavy-back"],[16,"heavy-open"],[20,"heavy-settle"],[25,"heavy-ready"]],
    },
    dualblades: {
      charge: [[0,"light-ready"],[6,"light-charge"]],
      release: [[0,"light-charge"],[3,"light-drive"],[6,"light-flight"],[9,"light-cut"],[12,"light-land"],[16,"light-check"],[22,"light-ready"]],
      follow: [[0,"light-ready"],[2,"light-combo-load"],[5,"light-combo-cut"]],
    },
  },
  frames: {
    "heavy-ready": {"file":"../Broadsword/V3/Frames/ready.png","label":"大刀持刀"},
    "light-ready": {"file":"../DualBlades/Frames/ready.png","label":"双刃持刀"},
    "light-combo-load": {"file":"../DualBlades/Frames/right-load.png","label":"接右斩 · 引刃"},
    "light-combo-cut": {"file":"../DualBlades/Frames/right-cut.png","label":"接右斩 · 出刃"},
    "heavy-charge": {"file":"Frames/heavy-charge.png","tick":0,"support":"right","lift":0,"label":"沉髋双手蓄力","grip":[532,568]},
    "heavy-wind": {"file":"Frames/heavy-wind.png","tick":4,"support":"right","lift":0,"label":"引大刀"},
    "heavy-sweep": {"file":"Frames/heavy-sweep.png","tick":8,"support":"right","lift":0,"label":"身前横扫"},
    "heavy-back": {"file":"Frames/heavy-back.png","tick":12,"support":"right","lift":0,"label":"借右脚作轴扫向背侧"},
    "heavy-open": {"file":"Frames/heavy-open.png","tick":16,"support":"right","lift":0,"label":"回旋带刀"},
    "heavy-settle": {"file":"Frames/heavy-settle.png","tick":20,"support":"right","lift":0,"label":"双脚落稳"},
    "light-charge": {"file":"Frames/light-charge.png","tick":0,"support":"right","lift":0,"label":"双刃低身蓄力","grip":[558,516]},
    "light-drive": {"file":"Frames/light-drive.png","tick":3,"support":"left","lift":0,"label":"后脚蹬地"},
    "light-flight": {"file":"Frames/light-flight.png","tick":6,"support":"left","lift":0.095,"label":"低身离地突进"},
    "light-cut": {"file":"Frames/light-cut.png","tick":9,"support":"right","lift":0.065,"label":"前送右刃"},
    "light-land": {"file":"Frames/light-land.png","tick":12,"support":"right","lift":0,"label":"右脚落地"},
    "light-check": {"file":"Frames/light-check.png","tick":16,"support":"right","lift":0,"label":"制动收刀"},
  }
};
