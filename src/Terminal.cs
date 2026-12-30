using System.Collections.Generic;
using SDModKit.Content;
using UnityEngine;

namespace MaterialAutomation
{
    /// <summary>Shows a whole factory on one screen. The counting is in Factory, the window in PanelWindow.</summary>
    public sealed class ControlTerminal : Machine
    {
        public const string PartAsset = "MAControlTerminal";
        public const byte Power = 3;
        public const float Watts = 250f;
        private static readonly Dictionary<Memory, Factory> Factories = new Dictionary<Memory, Factory>();

        public override void OnWorldExit() => Factories.Clear();
        public static void Clear() => Factories.Clear();

        public override void OnPartRemoved(uint shipId, ushort partId)
        {
            if (Machines.TryGet(shipId, partId, out Memory memory)) Factories.Remove(memory);
            StatusLink.Write(shipId, partId, "");
            base.OnPartRemoved(shipId, partId);
        }

        internal static bool TryGet(uint ship, ushort part, out Factory factory, out bool powered)
        {
            factory = null;
            powered = false;
            if (!Machines.TryGet(ship, part, out Memory memory) || !Factories.TryGetValue(memory, out factory)) return false;
            powered = memory.On;
            return true;
        }

        public override void ServerTick(ContentPart part, float deltaTime)
        {
            Memory memory = Machines.Of(part);
            if (!Factories.TryGetValue(memory, out Factory factory)) Factories[memory] = factory = new Factory();
            memory.PowerSocket = Power;
            memory.Watts = Watts;
            // It asks for power all the time, because its screen is never off.
            float share = memory.Share = memory.Working ? PowerShare(part, Power) : 0f;
            memory.Working = true;
            // It keeps counting without power, so the graphs have no holes in them afterwards.
            factory.Tick(part, deltaTime);
            if (!Every(part, memory, deltaTime, 0.5f)) return;
            memory.On = share > 0.2f;
            memory.Level = memory.On ? 1f : 0f;
            if (!memory.On)
            {
                memory.Say(Lamp.NoPower, "Needs " + Watts + " W", "power");
                StatusLink.Write(part.ShipId, part.PartId, "");
                return;
            }
            int machines = factory.Machines, running = factory.Running;
            memory.Say(Lamp.Running, machines == 0 ? "No machines connected" : running + " of " + machines + " machines running");
            StatusLink.Write(part.ShipId, part.PartId, machines == 0 ? "FACTORY\nno machines" : "FACTORY\n" + running + " of " + machines + "\nrunning");
        }
    }
}
