using SatisfactoryLedger.SharedKernel;

namespace SatisfactoryLedger.World.Domain;

public abstract record FuelBurn
{
    private FuelBurn()
    {
    }

    public sealed record Known(Rate PerMinute) : FuelBurn;

    public sealed record NotKnown : FuelBurn;

    public abstract record NoOneRefuels : FuelBurn
    {
        private NoOneRefuels()
        {
        }

        public sealed record NoDroneRefuels : NoOneRefuels;

        public sealed record NoVehicleRefuels : NoOneRefuels;
    }
}
