const broadswordRig = {
  schema: "inkblade/broadsword-ground-rig/1",
  status: "approved",
  approvedDate: "2026-12-09",
  tickRate: 60,
  basis: "向前为屏幕左、向上为正。脚点相对整段连招起点，刀柄相对肩中心。刀身投影可取负值，表示横向转刀后刀尖朝身后。刻度 0 是起始取样，阶段区间左闭右开。仅作美术参考。",
  fields: {
    body: ["rootForward", "hipUp", "torsoLeanDegrees", "shoulderTwist"],
    feet: ["nearForward", "nearLift", "farForward", "farLift"],
    grip: ["forwardFromShoulder", "upFromShoulder", "angleDegrees", "signedProjection", "groundPinWeight"]
  },
  rig: {torso:.53, headOffset:.225, headRadius:.112, thigh:.55, shin:.54, ankleHeight:.075, upperArm:.30, forearm:.28},
  weapon: {
    sockets: {near:.10, far:-.105},
    handle: [-.225,.205],
    edge: [[.205,.046],[.43,.085],[.82,.112],[1.04,.073],[1.12,-.017],[1.015,-.094],[.57,-.102],[.205,-.063]]
  },
  poses: {
    ready:      {body:[0,1.04,8,.06],      feet:[.30,0,-.31,0],  grip:[.255,-.275,22,.90,0]},
    slashLoad:  {body:[-.055,1.04,-5,-.06],feet:[.30,0,-.31,0],  grip:[.115,-.24,11,.31,0]},
    slashCoil:  {body:[-.045,1.018,-9,-.085],feet:[.34,.08,-.31,0],grip:[-.105,-.205,7,-.82,0]},
    slashStep:  {body:[.08,.99,8,-.032],   feet:[.55,.09,-.31,0],grip:[.105,-.215,4,-.47,0]},
    slashLead:  {body:[.18,.955,15,.028],  feet:[.66,0,-.31,0],  grip:[.24,-.24,2,.24,0]},
    slashCut:   {body:[.285,.93,19,.075],  feet:[.66,0,-.31,0],  grip:[.35,-.195,-2,1,0]},
    slashBrake: {body:[.33,.92,18,.062],   feet:[.66,0,-.31,0],  grip:[.27,-.21,-5,.79,0]},
    slashFollow:{body:[.36,.974,12,.03],   feet:[.66,0,-.15,.11],grip:[.19,-.27,-4,.70,0]},
    slashLift:  {body:[.34,1.015,10,.05],  feet:[.66,0,.05,0],   grip:[.23,-.255,13,.82,0]},
    link:       {body:[.35,1.04,8,.06],    feet:[.66,0,.05,0],   grip:[.255,-.275,22,.90,0]},
    slamLift:   {body:[.33,1.02,2,-.055],  feet:[.66,0,.05,0],   grip:[.10,.14,96,.95,0]},
    slamCoil:   {body:[.30,1.025,-10,-.075],feet:[.68,.08,.05,0],grip:[-.04,.32,115,1,0]},
    slamStep:   {body:[.40,1.015,-3,-.055],feet:[.88,.075,.05,0],grip:[.03,.33,104,1,0]},
    slamDrop:   {body:[.49,.95,14,.02],    feet:[.98,.035,.05,0],grip:[.18,.08,24,1,0]},
    slamLand:   {body:[.56,.81,35,.055],   feet:[1,0,.05,0],     grip:[.26,-.20,-72,1,1]},
    slamWeight: {body:[.59,.755,36,.06],   feet:[1,0,.05,0],     grip:[.22,-.11,-76,1,1]},
    slamBrace:  {body:[.59,.79,32,.052],   feet:[1,0,.05,0],     grip:[.22,-.12,-72,1,1]},
    slamRelease:{body:[.60,.85,25,.045],   feet:[1,0,.05,0],     grip:[.21,-.08,-59,.97,0]},
    slamFollow: {body:[.63,.93,16,.04],    feet:[1,0,.23,.10],   grip:[.20,-.22,-29,.94,0]},
    slamRise:   {body:[.70,.99,10,.055],   feet:[1,0,.39,0],     grip:[.23,-.27,6,.90,0]},
    finish:     {body:[.70,1.04,8,.06],    feet:[1,0,.39,0],     grip:[.255,-.275,22,.90,0]}
  },
  clips: [
    {
      id: "slash", label: "一段 · 横展", phases: [10,4,12],
      note: "双手在腰胸前回引刀柄，前脚落地时转肩横送。刀身先因侧视投影变短，再向身前展开；收刀后接原来的砸地起手。",
      keys: [[0,"ready","持刀准备"],[4,"slashLoad","转肩带刀"],[7,"slashCoil","回身引刀"],[9,"slashStep","跨步送刀"],
        [10,"slashLead","转腰出刀"],[12,"slashCut","身前横展"],[14,"slashBrake","收刀卸力"],
        [19,"slashFollow","后脚跟进"],[23,"slashLift","提刀回稳"],[26,"link","接砸地起手"]]
    },
    {
      id: "slam", label: "二段 · 砸地", phases: [12,5,13],
      timing: "起手 12、总长 30 来自基线；活跃 5、后摇 13 为预览拆分。",
      impact: {tick:12, forward:1.47},
      note: "举刀过头后快速沉髋；第 12 刻度刀刃触地，随后压刀、拔刀、跟步回稳。触点与环形提示仅用于画面。",
      keys: [[0,"link","接横展收势"],[4,"slamLift","借势举刀"],[8,"slamCoil","刀过头顶"],
        [10,"slamStep","跨步蓄落"],[11,"slamDrop","送刀下坠"],[12,"slamLand","落脚 · 刀刃触地"],
        [14,"slamWeight","沉髋压刀"],[16,"slamBrace","贴地承重"],[18,"slamRelease","提刀离地"],
        [22,"slamFollow","后脚收进"],[26,"slamRise","起身回稳"],[30,"finish","结束持刀姿"]]
    }
  ]
};
