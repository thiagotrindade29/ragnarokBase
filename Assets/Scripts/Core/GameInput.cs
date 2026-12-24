using UnityEngine;

namespace Solverde
{
    /// <summary>O que o jogo precisa saber da entrada. Testes automatizados fornecem a propria fonte.</summary>
    public interface IInputSource
    {
        Vector2 Pointer { get; }
        bool ClickDown { get; }
        bool ClickHeld { get; }
        bool Cancel { get; }
        /// <summary>Botao direito: desiste da mira.</summary>
        bool Back { get; }
        /// <summary>+1 aproxima, -1 afasta, 0 parado.</summary>
        int Zoom { get; }
        CharacterAction? Action { get; }
        /// <summary>Abre ou fecha a mochila.</summary>
        bool Bag { get; }
        /// <summary>Abre ou fecha a janela do personagem.</summary>
        bool Character { get; }
        /// <summary>Usa a pocao mais adequada.</summary>
        bool Potion { get; }
        /// <summary>Abre ou fecha a janela de habilidades.</summary>
        bool Skills { get; }
        /// <summary>Habilidade da barra a usar, de 1 a 9; 0 = nenhuma.</summary>
        int Cast { get; }
        /// <summary>Senta ou levanta.</summary>
        bool Sit { get; }
    }

    /// <summary>Ponto unico de leitura de entrada.</summary>
    public static class GameInput
    {
        private static readonly IInputSource Device = new DeviceInput();
        private static IInputSource source = Device;

        public static void Use(IInputSource custom) => source = custom ?? Device;

        public static Vector2 Pointer => source.Pointer;
        public static bool ClickDown => source.ClickDown;
        public static bool ClickHeld => source.ClickHeld;
        public static bool Cancel => source.Cancel;
        public static bool Back => source.Back;
        public static int Zoom => source.Zoom;
        public static bool Bag => source.Bag;
        public static bool Character => source.Character;
        public static bool Potion => source.Potion;
        public static bool Skills => source.Skills;
        public static int Cast => source.Cast;
        public static bool Sit => source.Sit;
        /// <summary>Teclas F1 a F4: demonstram Attack, Skill, Hit e Death.</summary>
        public static CharacterAction? DemoAction() => source.Action;

        /// <summary>O mouse so vale com o jogo em foco e o cursor sobre a imagem: rolar ou clicar em outra janela nao afeta o jogo.</summary>
        public static bool PointerInside(Vector2 p, int width, int height, bool focused) => focused && p.x >= 0f && p.y >= 0f && p.x < width && p.y < height;

        private class DeviceInput : IInputSource
        {
            private static bool Inside => PointerInside(Input.mousePosition, Screen.width, Screen.height, Application.isFocused);
            public Vector2 Pointer => Input.mousePosition;
            public bool ClickDown => Inside && Input.GetMouseButtonDown(0);
            public bool ClickHeld => Inside && Input.GetMouseButton(0);
            public bool Back => Inside && Input.GetMouseButtonDown(1);
            public bool Cancel => Input.GetKeyDown(KeyCode.Escape);
            public bool Bag => Input.GetKeyDown(KeyCode.I);
            public bool Character => Input.GetKeyDown(KeyCode.C);
            public bool Potion => Input.GetKeyDown(KeyCode.Q);
            public bool Skills => Input.GetKeyDown(KeyCode.K);
            public int Cast { get { for (int i = 0; i < 9; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) return i + 1; return 0; } }
            public bool Sit => Input.GetKeyDown(KeyCode.X);
            public int Zoom { get { float y = Inside ? Input.mouseScrollDelta.y : 0f; return y > 0.01f ? 1 : y < -0.01f ? -1 : 0; } }
            public CharacterAction? Action
            {
                get
                {
                    if (Input.GetKeyDown(KeyCode.F1)) return CharacterAction.Attack;
                    if (Input.GetKeyDown(KeyCode.F2)) return CharacterAction.Skill;
                    if (Input.GetKeyDown(KeyCode.F3)) return CharacterAction.Hit;
                    if (Input.GetKeyDown(KeyCode.F4)) return CharacterAction.Death;
                    return null;
                }
            }
        }
    }
}
