using WobblyMods.Core;
using Xunit;

namespace WobblyMods.Core.Tests
{
    public class TrainCarNamesTests
    {
        [Theory]
        [InlineData("Train_Engine(Clone)")]
        [InlineData("Train_Carriage_02")]
        [InlineData("Locomotive")]
        [InlineData("Train_Rail_Car")]
        [InlineData("Train_Quiet_Car")]
        [InlineData("PassengerWagon")]
        public void WholeCars_Match(string name) => Assert.True(TrainCarNames.LooksLikeCar(name));

        [Theory]
        [InlineData("Train_Wheel_L")]
        [InlineData("Train_Carriage_Door")]
        [InlineData("TrainTrack_Straight")]
        [InlineData("Train_Station_Sign")]
        [InlineData("Vehicle_MuscleCar")]
        [InlineData("")]
        [InlineData(null)]
        public void PartsAndOthers_DoNotMatch(string name) => Assert.False(TrainCarNames.LooksLikeCar(name));
    }
}
