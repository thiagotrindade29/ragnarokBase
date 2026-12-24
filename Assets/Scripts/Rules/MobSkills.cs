using System;
using System.Collections.Generic;

namespace Solverde.Rules
{
    /// <summary>Habilidade de monstro, inteira em dados: lista "skills" de cada um em Resources/Data/combat.json. Zero = nao se aplica.</summary>
    [Serializable]
    public class MobSkill
    {
        public string id, name;
        /// <summary>Gatilho por vida: so vale com esta parte da vida ou menos, e entao sai sem esperar o sorteio.</summary>
        public float hpBelow;
        /// <summary>Chance a cada verificacao, de 0 a 1.</summary>
        public float chance;
        /// <summary>Segundos de aviso antes do efeito e segundos ate poder repetir.</summary>
        public float cast, cooldown;
        /// <summary>Quantas vezes por luta; 0 = sem limite.</summary>
        public int maxUses;
        /// <summary>Area do efeito em tiles, vista de cima (ver <see cref="Ground"/>).</summary>
        public float radius;
        /// <summary>Marca o chao onde o alvo estava, ate esta distancia. 0 = em volta do proprio monstro.</summary>
        public float reach;
        /// <summary>Multiplica o ataque. Magia nao erra nem da critico: quem ficar na area leva.</summary>
        public float power;
        /// <summary>Veneno: parte da vida maxima perdida a cada tantos segundos.</summary>
        public float poison, every;
        /// <summary>Duracao do veneno, da furia ou da couraca, e quanto a furia acelera os golpes.</summary>
        public float seconds, haste;
        /// <summary>Corredor na direcao do alvo: comprimento em tiles, a partir do monstro. A largura e o dobro de radius.</summary>
        public float length;
        /// <summary>Segundos de atordoamento e quantos tiles puxa para perto quem estiver na area.</summary>
        public float stun, pull;
        /// <summary>Parte da defesa que ele ganha por seconds.</summary>
        public float harden;
        /// <summary>Chama count monstros desta especie para a luta.</summary>
        public string summon;
        public int count;

        public bool Aimed => reach > 0f;
        public bool Area => radius > 0f;
        public bool Line => length > 0f;
        /// <summary>De que distancia ele resolve usar.</summary>
        public float Range => Line ? length : Aimed ? reach : radius;

        /// <summary>Quem esta a (dx, dy) do centro da magia e atingido? (ax, ay) e a direcao travada no comeco do preparo.</summary>
        public bool Catches(float dx, float dy, float ax, float ay) => Line ? Ground.Along(dx, dy, ax, ay, length, radius) : Ground.Inside(dx, dy, radius);
    }

    /// <summary>Areas no chao: a camera olha de cima e de frente, entao um circulo aparece achatado. A regra usa a mesma forma do desenho.</summary>
    public static class Ground
    {
        public const float Flat = 0.8f;
        /// <summary>Distancia de tiro em tiles, como no tabuleiro: a diagonal vale 1.</summary>
        public static float Tiles(float dx, float dy) => Math.Max(Math.Abs(dx), Math.Abs(dy));
        public static bool Inside(float dx, float dy, float radius) => dx * dx + dy * dy / (Flat * Flat) <= radius * radius;

        /// <summary>Corredor de pontas redondas que sai do ponto zero na direcao (ax, ay): comprimento length, largura 2 x radius.</summary>
        public static bool Along(float dx, float dy, float ax, float ay, float length, float radius) => Off(dx, dy, ax, ay, length, radius) <= radius;

        /// <summary>Distancia, no plano do chao, ate a linha do meio do corredor.</summary>
        public static float Off(float dx, float dy, float ax, float ay, float length, float radius)
        {
            dy /= Flat; ay /= Flat;
            float size = (float)Math.Sqrt(ax * ax + ay * ay);
            if (size < 1e-4f) { ax = 0f; ay = -1f; } else { ax /= size; ay /= size; }
            float t = Math.Max(radius, Math.Min(length - radius, dx * ax + dy * ay)), x = dx - ax * t, y = dy - ay * t;
            return (float)Math.Sqrt(x * x + y * y);
        }
    }

    /// <summary>Escolhe quando o monstro usa cada habilidade: recarga, limite de usos, vida e sorteio de tempos em tempos.</summary>
    public class MobSkillBook
    {
        public const float CheckEvery = 3f;

        private readonly MobSkill[] skills;
        private readonly IDice dice;
        private readonly Dictionary<string, float> resting = new Dictionary<string, float>();
        private readonly Dictionary<string, int> used = new Dictionary<string, int>();
        private float check = CheckEvery;

        public MobSkillBook(MobSkill[] skills, IDice dice) { this.skills = skills ?? Array.Empty<MobSkill>(); this.dice = dice; }

        /// <summary>A luta acabou: tudo volta ao comeco.</summary>
        public void Reset() { resting.Clear(); used.Clear(); check = CheckEvery; }

        public void Tick(float seconds) { foreach (MobSkill s in skills) if (resting.TryGetValue(s.id, out float left)) resting[s.id] = left - seconds; }

        /// <summary>Chamado enquanto ele luta e pode agir. Nulo = segue nos golpes comuns.</summary>
        public MobSkill Choose(float seconds, float hpPart, float distance)
        {
            foreach (MobSkill s in skills) if (s.hpBelow > 0f && hpPart <= s.hpBelow && Usable(s, distance)) return Use(s);
            if ((check -= seconds) > 0f) return null;
            check = CheckEvery;
            foreach (MobSkill s in skills) if (s.hpBelow <= 0f && Usable(s, distance) && dice.Roll() < s.chance) return Use(s);
            return null;
        }

        private bool Usable(MobSkill s, float distance) =>
            (!resting.TryGetValue(s.id, out float left) || left <= 0f) && (s.maxUses == 0 || !used.TryGetValue(s.id, out int n) || n < s.maxUses) && (!s.Area || distance <= s.Range);

        private MobSkill Use(MobSkill s)
        {
            resting[s.id] = s.cooldown + s.cast;
            used[s.id] = used.TryGetValue(s.id, out int n) ? n + 1 : 1;
            return s;
        }
    }
}
