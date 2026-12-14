// Diagnostic examples for the 2026-12-14 review. Uses Combat directly, no Unity player loop.
using System;
using System.Numerics;
using InkBlade.Combat;

static class Review
{
    static void Main()
    {
        foreach (var energy in new[] { 0, 100 })
        {
            var fighter = new TrainingTarget(100);
            var input = new LongswordInput(fighter.Actions);
            for (int i = 0; i < 30 * energy; i++) fighter.AdvanceEnergy();
            input.Handle(CombatButton.AttackPressed);
            input.Handle(CombatButton.AttackReleased);
            for (int i = 1; i < 17; i++) input.Advance();
            var timing = new ActionTiming(1, 2, 3);
            Console.Write($"Recovery frame {fighter.Actions.Frame}, energy {fighter.Energy}: ");
            bool paid = fighter.TryStartUltimate(timing);
            bool cancel = !paid && input.TryCancelRecovery(FighterAction.Ultimate, timing);
            Console.WriteLine($"TryStartUltimate={paid}, cancel={cancel}, state={fighter.Actions.State}, remaining={fighter.Energy}");
        }
        foreach (float yScale in new[] { .8f, 1.25f })
        {
            var qi = new LongswordSwordQi();
            qi.Launch(3, Vector2.Zero, new Vector2(322f/193 * .8f, 328f/193 * yScale), false, 10);
            var target = new TrainingTarget(100);
            var box = CombatBox.Hurtbox(new Vector2(3, 0), 0, .2f, .1f, 1.7f);
            float bottom = qi.Hitbox(.25f).Bottom;
            while (qi.IsFlying)
            {
                qi.Resolve(null, target, box, .25f, true);
                qi.Advance();
            }
            Console.WriteLine($"Body Y scale model {yScale}: bottom={bottom:F4}, HP={target.Health}");
        }
        var attack = CombatBox.Forward(Vector2.Zero, false, 1.52f, .25f, .25f, 1.45f);
        foreach (float gap in new[] { 1.76f, 1.76f - 4f/60 })
        {
            var player = CombatBox.Hurtbox(new Vector2(gap, 0), 0, .2f, .1f, 1.7f);
            Console.WriteLine($"Box model gap={gap:F4}: overlap={attack.Overlaps(player)}");
        }
        // Aligned frame boundaries, dynamic sampling then consume on the next fixed tick.
        foreach (int hz in new[] { 30, 60 })
        {
            int Sample(int ms) => (int)Math.Ceiling(ms * hz / 1000d) * 60 / hz;
            int held = Sample(502) - Sample(20);
            var actions = new FighterActions();
            var input = new LongswordInput(actions);
            input.Handle(CombatButton.AttackPressed);
            for (int i = 0; i < held; i++) input.Advance();
            input.Handle(CombatButton.AttackReleased);
            Console.WriteLine($"Sampling model {hz} Hz: ticks={held}, state={actions.State}");
        }
    }
}
