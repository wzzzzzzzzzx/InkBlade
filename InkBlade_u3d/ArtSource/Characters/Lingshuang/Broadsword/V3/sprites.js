const broadswordSprites = {
  "schema": "inkblade/broadsword-sprites/3",
  "status": "approved",
  "approvedDate": "2026-12-10",
  "facing": "left",
  "pixelsPerUnit": 193,
  "canvasPx": [
    1024,
    896
  ],
  "pivotTopLeftPx": [
    520,
    760
  ],
  "sourceRig": "../../../../Weapons/Broadsword/broadsword-rig-data.js",
  "backdrop": "../../../../../Assets/Sprites/SpriteImportLab/BambooMoon.png",
  "playback": {
    "slash": [
      [
        0,
        "ready"
      ],
      [
        5,
        "sweep-windup"
      ],
      [
        10,
        "sweep-turn"
      ],
      [
        12,
        "sweep-out"
      ],
      [
        14,
        "sweep-brake"
      ],
      [
        18,
        "sweep-follow"
      ],
      [
        23,
        "ready"
      ]
    ],
    "slam": [
      [
        0,
        "ready"
      ],
      [
        4,
        "slam-raise"
      ],
      [
        7,
        "slam-overhead"
      ],
      [
        11,
        "slam-drop"
      ],
      [
        12,
        "slam-contact"
      ],
      [
        14,
        "slam-weight"
      ],
      [
        17,
        "slam-lift"
      ],
      [
        22,
        "slam-follow"
      ],
      [
        27,
        "ready"
      ]
    ]
  },
  "frames": {
    "ready": {"file":"Frames/ready.png","clip":"slash","tick":0,"side":"near","tip":[299,383],"guard":[448,464],"blade":{"edge":[360,442],"spine":[360,413]}},
    "sweep-windup": {"file":"Frames/sweep-windup.png","clip":"slash","tick":7,"side":"far","tip":[796,499],"guard":[606,505],"blade":{"edge":[715,531],"spine":[715,503]}},
    "sweep-turn": {"file":"Frames/sweep-turn.png","clip":"slash","tick":10,"side":"near","tip":[415,481],"guard":[463,496],"blade":{"edge":[436,511],"spine":[436,488]}},
    "sweep-out": {"file":"Frames/sweep-out.png","clip":"slash","tick":12,"side":"near","tip":[179,492],"guard":[418,509],"blade":{"edge":[286,531],"spine":[286,499]}},
    "sweep-brake": {"file":"Frames/sweep-brake.png","clip":"slash","tick":14,"side":"near","tip":[281,500],"guard":[437,510],"blade":{"edge":[349,530],"spine":[349,506]}},
    "sweep-follow": {"file":"Frames/sweep-follow.png","clip":"slash","tick":19,"side":"near","tip":[302,508],"guard":[448,521],"blade":{"edge":[363,538],"spine":[363,513]}},
    "slam-raise": {"file":"Frames/slam-raise.png","clip":"slam","tick":4,"side":"near","tip":[496,200],"guard":[498,394],"blade":{"edge":[523,303],"spine":[496,303]}},
    "slam-overhead": {"file":"Frames/slam-overhead.png","clip":"slam","tick":8,"side":"far","tip":[559,120],"guard":[460,314],"blade":{"edge":[550,200],"spine":[519,200]}},
    "slam-drop": {"file":"Frames/slam-drop.png","clip":"slam","tick":11,"side":"far","tip":[185,332],"guard":[370,434],"blade":{"edge":[279,407],"spine":[287,386]}},
    "slam-contact": {"file":"Frames/slam-contact.png","clip":"slam","tick":12,"side":"near","tip":[344,760],"guard":[435,561],"blade":{"edge":[408,660],"spine":[382,660]}},
    "slam-weight": {"file":"Frames/slam-weight.png","clip":"slam","tick":14,"side":"near","tip":[350,760],"guard":[425,565],"blade":{"edge":[400,680],"spine":[369,680]}},
    "slam-lift": {"file":"Frames/slam-lift.png","clip":"slam","tick":18,"side":"near","tip":[331,718],"guard":[461,544],"blade":{"edge":[411,650],"spine":[380,650]}},
    "slam-follow": {"file":"Frames/slam-follow.png","clip":"slam","tick":22,"side":"near","tip":[284,600],"guard":[459,510],"blade":{"edge":[366,584],"spine":[364,556]}}
  }
};
