namespace Solverde
{
    /// <summary>Sorting Layers do jogo, do fundo para a frente.</summary>
    public static class Layers
    {
        public const string Ground = "Piso";
        public const string Paths = "Caminhos";
        public const string LowPlants = "VegetacaoBaixa";
        public const string Shadows = "Sombras";
        /// <summary>Objetos e personagens dividem esta camada: a ordem entre eles vem do Y dos pes (YSort).</summary>
        public const string World = "Mundo";
        public const string Upper = "Superiores";
        public const string Effects = "Efeitos";

        public static readonly string[] All = { Ground, Paths, LowPlants, Shadows, World, Upper, Effects };
    }
}
