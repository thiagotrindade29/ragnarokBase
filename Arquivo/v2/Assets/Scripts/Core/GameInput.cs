using UnityEngine;

namespace Solverde
{
    /// <summary>Ponto unico de leitura de entrada. Trocar para o Input System altera apenas este arquivo.</summary>
    public static class GameInput
    {
        public static Vector3 Pointer => Input.mousePosition;
        public static bool ClickDown => Input.GetMouseButtonDown(0);
        public static bool ClickHeld => Input.GetMouseButton(0);
        public static bool Cancel => Input.GetKeyDown(KeyCode.Escape);

        /// <summary>Teclas 1 a 4: demonstram Attack, Skill, Hit e Death.</summary>
        public static CharacterAction? DemoAction()
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) return CharacterAction.Attack;
            if (Input.GetKeyDown(KeyCode.Alpha2)) return CharacterAction.Skill;
            if (Input.GetKeyDown(KeyCode.Alpha3)) return CharacterAction.Hit;
            if (Input.GetKeyDown(KeyCode.Alpha4)) return CharacterAction.Death;
            return null;
        }
    }
}
