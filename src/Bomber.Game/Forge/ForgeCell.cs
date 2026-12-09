namespace Bomber.Game.Forge;
public readonly record struct ForgeCell(ForgeTerrain Terrain = ForgeTerrain.Floor, int Tier = 0, int RampX = 0, int RampZ = 0, ForgeProp Prop = ForgeProp.None, int Spawn = 0);
