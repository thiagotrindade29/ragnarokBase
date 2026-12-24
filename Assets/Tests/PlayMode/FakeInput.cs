using Solverde;
using UnityEngine;

/// <summary>Entrada simulada dos testes: cliques em pontos do mundo, convertidos para a tela.</summary>
public class FakeInput : IInputSource
{
    /// <summary>Ponto do mundo sob o cursor, convertido na leitura: mira na imagem que esta na tela.</summary>
    public Vector2 Target { get; set; }
    public Vector2 Pointer => OnScreen ?? WorldView.Current.WorldToScreen(Target);
    /// <summary>Ponto fixo da tela, para clicar na interface.</summary>
    public Vector2? OnScreen { get; set; }
    public bool Bag { get; set; }
    public bool Character { get; set; }
    public bool Potion { get; set; }
    public bool Skills { get; set; }
    public int Cast { get; set; }
    public bool Sit { get; set; }
    public bool ClickDown { get; set; }
    public bool ClickHeld { get; set; }
    public bool Cancel { get; set; }
    public bool Back { get; set; }
    public int Zoom { get; set; }
    public CharacterAction? Action { get; set; }
}
