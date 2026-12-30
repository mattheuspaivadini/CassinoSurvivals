using System;
using System.Collections.Generic;
using Godot;

/// <summary>
/// Mini-palco animado em tempo real (60 FPS, #61) exibido no painel de detalhes do Almanaque.
/// - Inimigos & Bosses: spritesheets reais + mecânicas completas (Fichona realmente morrendo e se dividindo
///   em Fichas reais via Troco, Garrafa explodindo em poça ácida, Copas invocando Coraçõezinhos reais, etc.).
/// - Armas: personagem do jogador real empunhando a arma real e disparando as balas reais do jogo
///   contra inimigos Ficha animados com barras de HP e dano em tempo real.
/// - Passivas & Cassino: moldura real com efeitos temáticos pulsantes.
/// </summary>
public partial class CodexPreviewStage : Control
{
    CodexEntry currentEntry;
    CodexUnlockState currentState;
    EnemyData previewEnemy;
    WeaponData previewWeapon;
    WeaponEvolutionId previewEvolution;
    WeaponData evoBaseWeapon;
    Texture2D evoCustomWeaponSprite;
    Texture2D evoBaseWeaponIcon;
    Texture2D evoPassiveIcon;
    Texture2D staticIcon;
    AtlasTexture realBulletTex;

    AnimatedSprite2D animSprite;
    Label liveTag;

    // Sprites auxiliares reais (jogador, Ficha, Coraçãozinho, ficha dourada) para demonstrações fiéis
    AtlasTexture[] playerFrames;
    AtlasTexture[] fichaFrames;
    AtlasTexture[] coracaoFrames;
    Texture2D goldenChipTex;

    float time;
    string currentAnim = string.Empty;

    struct MiniProj
    {
        public Vector2 Pos;
        public Vector2 Vel;
        public float Life;
        public float MaxLife;
        public int PierceLeft;
        public int HitMask;
    }

    struct MiniTarget
    {
        public Vector2 BasePos;
        public float Hp;
        public float MaxHp;
        public float FlashTimer;
        public float RespawnTimer;
    }

    readonly List<MiniProj> projectiles = new List<MiniProj>(32);
    readonly MiniTarget[] weaponTargets = new MiniTarget[3];
    float weaponFireTimer;
    float muzzleFlashTimer;

    public CodexPreviewStage()
    {
        ProcessMode = ProcessModeEnum.Always;
        ClipContents = true;
        CustomMinimumSize = new Vector2(360f, 188f);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Ready()
    {
        animSprite = new AnimatedSprite2D
        {
            TextureFilter = TextureFilterEnum.Nearest,
            Visible = false,
            ZIndex = 2,
        };
        AddChild(animSprite);

        liveTag = new Label
        {
            Text = "● AO VIVO",
            AnchorLeft = 1f, AnchorRight = 1f,
            AnchorTop = 0f, AnchorBottom = 0f,
            OffsetLeft = -112f, OffsetRight = -10f,
            OffsetTop = 6f, OffsetBottom = 26f,
            HorizontalAlignment = HorizontalAlignment.Right,
            MouseFilter = MouseFilterEnum.Ignore,
            ZIndex = 4,
            Visible = false,
        };
        liveTag.AddThemeFontSizeOverride("font_size", 11);
        liveTag.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        liveTag.AddThemeColorOverride("font_color", CasinoUiTheme.Emerald);
        CasinoUiTheme.ApplyOutline(liveTag, 3, shadow: false);
        AddChild(liveTag);

        LoadAuxiliarySprites();
    }

    public override void _ExitTree()
    {
        PausePreview(releaseFrames: true);
    }

    /// <summary>Pausa a animação do palco (evita AnimatedSprite2D rodar em background com ProcessMode = Always).</summary>
    public void PausePreview(bool releaseFrames = false)
    {
        if (animSprite != null && IsInstanceValid(animSprite))
        {
            animSprite.Stop();
            animSprite.Visible = false;
            if (releaseFrames) animSprite.SpriteFrames = null;
        }
        if (liveTag != null && IsInstanceValid(liveTag))
            liveTag.Visible = false;
        projectiles.Clear();
        currentAnim = string.Empty;
    }

    void LoadAuxiliarySprites()
    {
        if (playerFrames == null)
            playerFrames = SliceStrip("res://assets/Dicehead and Casino Asset Pack/Player/Player_Idle.png", 32, 32, 5);
        if (fichaFrames == null)
            fichaFrames = SliceStrip("res://assets/Dicehead and Casino Asset Pack/Enemies/Poker_Chip/Poker_Chip_Chase.png", 32, 32, 6);
        if (coracaoFrames == null)
            coracaoFrames = SliceStrip("res://assets/sprites/spritesheet_coracao_pequeno_frente.png", 40, 40, 4);
        goldenChipTex ??= CasinoUiTheme.LoadTexture("res://assets/sprites/ficha_dourada.png");
    }

    static AtlasTexture[] SliceStrip(string path, int fw, int fh, int maxFrames)
    {
        var tex = CasinoUiTheme.LoadTexture(path);
        if (tex == null || tex.GetWidth() < fw || tex.GetHeight() < fh) return Array.Empty<AtlasTexture>();
        int count = Mathf.Clamp(tex.GetWidth() / fw, 1, maxFrames);
        var arr = new AtlasTexture[count];
        for (int i = 0; i < count; i++)
            arr[i] = new AtlasTexture { Atlas = tex, Region = new Rect2(i * fw, 0, fw, fh) };
        return arr;
    }

    AtlasTexture FrameAt(AtlasTexture[] frames, float fps)
    {
        if (frames == null || frames.Length == 0) return null;
        int idx = Mathf.PosMod((int)(time * fps), frames.Length);
        return frames[idx];
    }

    /// <summary>Configura o palco para uma entrada e estado do Almanaque (seguro também fora da árvore).</summary>
    public void Configure(CodexEntry entry, CodexUnlockState state, Texture2D portraitTexture)
    {
        LoadAuxiliarySprites();
        currentEntry = entry;
        currentState = state;
        staticIcon = portraitTexture;
        previewEnemy = null;
        previewWeapon = null;
        previewEvolution = WeaponEvolutionId.None;
        evoBaseWeapon = null;
        evoCustomWeaponSprite = null;
        evoBaseWeaponIcon = null;
        evoPassiveIcon = null;
        realBulletTex = null;
        projectiles.Clear();
        time = 0f;
        weaponFireTimer = 0.08f;
        muzzleFlashTimer = 0f;
        currentAnim = string.Empty;

        if (animSprite != null)
        {
            animSprite.Visible = false;
            animSprite.Stop();
            animSprite.SpriteFrames = null;
            animSprite.Modulate = Colors.White;
            animSprite.FlipH = false;
        }
        if (liveTag != null) liveTag.Visible = false;

        if (entry == null || state == CodexUnlockState.Locked)
        {
            QueueRedraw();
            return;
        }

        if (state == CodexUnlockState.Unlocked)
        {
            if (entry.PreviewEvolutionId.HasValue && WeaponEvolutionCatalog.TryGetSpec(entry.PreviewEvolutionId.Value, out var evoSpec))
            {
                previewEvolution = evoSpec.Id;
                if (!string.IsNullOrEmpty(evoSpec.WeaponResourcePath) && ResourceLoader.Exists(evoSpec.WeaponResourcePath))
                    evoBaseWeapon = GD.Load<WeaponData>(evoSpec.WeaponResourcePath);
                string customEvoPath = WeaponEvolutionCatalog.GetEvolvedSpritePath(evoSpec.Id);
                if (!string.IsNullOrEmpty(customEvoPath) &&
                    (ResourceLoader.Exists(customEvoPath) || System.IO.File.Exists(ProjectSettings.GlobalizePath(customEvoPath))))
                    evoCustomWeaponSprite = CasinoUiTheme.LoadTexture(customEvoPath);
                evoBaseWeaponIcon = CasinoUiTheme.LoadTexture(SlotMachineUI.WeaponFramePath(evoBaseWeapon));
                evoPassiveIcon = CasinoUiTheme.LoadTexture(LoungeModalUI.PassiveFramePath(evoSpec.RequiredPassive));
            }
            else if (entry.PreviewBossKind.HasValue)
                previewEnemy = EnemyCatalog.LoadBoss(entry.PreviewBossKind.Value);
            else if (entry.PreviewEnemyKind.HasValue)
                previewEnemy = EnemyCatalog.Load(entry.PreviewEnemyKind.Value);
            else if (entry.Id == CodexCatalog.GoldenVariantId)
                previewEnemy = EnemyCatalog.Load(EnemyKind.Ficha);
            else if (!string.IsNullOrEmpty(entry.PreviewWeaponPath) && ResourceLoader.Exists(entry.PreviewWeaponPath))
                previewWeapon = GD.Load<WeaponData>(entry.PreviewWeaponPath);

            if (previewWeapon != null)
            {
                if (previewWeapon.ProjectileSheet != null && previewWeapon.ProjectileRegion.Size.X > 0f)
                {
                    realBulletTex = new AtlasTexture
                    {
                        Atlas = previewWeapon.ProjectileSheet,
                        Region = previewWeapon.ProjectileRegion,
                    };
                }
                ResetWeaponTargets();
            }
            else if (previewEnemy != null && animSprite != null)
            {
                var frames = previewEnemy.GetOrBuildFrames();
                if (frames != null)
                {
                    animSprite.SpriteFrames = frames;
                    float baseH = previewEnemy.FrameHeight > 0 ? previewEnemy.FrameHeight : Mathf.Max(24, previewEnemy.FrameSize);
                    float targetH = previewEnemy.IsBoss ? 102f : (baseH >= 56 ? 88f : 68f);
                    float scale = Mathf.Clamp(targetH / baseH, 1.35f, 2.8f);
                    animSprite.Scale = new Vector2(scale, scale);
                    animSprite.Modulate = entry.Id == CodexCatalog.GoldenVariantId
                        ? new Color(1.0f, 0.90f, 0.28f)
                        : Colors.White;
                    animSprite.Visible = true;
                    PlaySpriteAnim("chase");
                }
            }
            if (liveTag != null) liveTag.Visible = true;
        }

        QueueRedraw();
    }

    void ResetWeaponTargets()
    {
        float maxHp = previewWeapon != null ? Mathf.Max(24f, previewWeapon.BaseDamage * 2.2f) : 30f;
        bool spread = previewWeapon != null && previewWeapon.ProjectilesPerShot > 1;
        weaponTargets[0] = new MiniTarget { BasePos = new Vector2(0.60f, spread ? 0.50f : 0.50f), Hp = maxHp, MaxHp = maxHp };
        weaponTargets[1] = new MiniTarget { BasePos = new Vector2(0.74f, spread ? 0.28f : 0.50f), Hp = maxHp, MaxHp = maxHp };
        weaponTargets[2] = new MiniTarget { BasePos = new Vector2(0.86f, spread ? 0.72f : 0.50f), Hp = maxHp, MaxHp = maxHp };
    }

    void PlaySpriteAnim(string name)
    {
        if (animSprite == null || animSprite.SpriteFrames == null) return;
        if (!animSprite.SpriteFrames.HasAnimation(name)) name = "chase";
        if (!animSprite.SpriteFrames.HasAnimation(name)) return;
        if (currentAnim == name && animSprite.IsPlaying()) return;
        currentAnim = name;
        animSprite.Play(name);
    }

    public override void _Process(double delta)
    {
        if (!IsVisibleInTree() || currentEntry == null) return;
        float dt = Mathf.Min((float)delta, 0.05f);
        time += dt;

        if (currentState == CodexUnlockState.Unlocked)
        {
            if (previewWeapon != null && previewWeapon.Behavior == WeaponData.WeaponBehavior.Ballistic)
                TickWeaponPreview(dt);
            else if (previewEnemy != null && animSprite != null) UpdateEnemySpriteTransform();
        }

        QueueRedraw();
    }

    void UpdateEnemySpriteTransform()
    {
        Vector2 size = Size.X > 10f ? Size : CustomMinimumSize;
        Vector2 center = size * 0.5f;
        float cycle = time % 4.4f;

        if (currentEntry.Id == CodexCatalog.GoldenVariantId)
        {
            // Ciclo: Dourado caminha com aura -> toma dano -> cai e solta Ficha Dourada real!
            if (cycle < 2.6f)
            {
                animSprite.Visible = true;
                animSprite.Position = new Vector2(center.X + Mathf.Sin(time * 2.4f) * 28f, center.Y + 4f);
                animSprite.Modulate = (cycle > 1.7f && cycle < 2.5f && ((int)(time * 16f) % 2 == 0))
                    ? Colors.White
                    : new Color(1.0f, 0.90f, 0.28f);
                PlaySpriteAnim("chase");
            }
            else
            {
                animSprite.Visible = false;
            }
            return;
        }

        switch (previewEnemy.Behavior)
        {
            case EnemyBehavior.Espadas:
                animSprite.Visible = true;
                if (cycle < 1.3f)
                {
                    animSprite.Position = new Vector2(size.X * 0.24f, center.Y + Mathf.Sin(time * 4f) * 4f);
                    PlaySpriteAnim("chase");
                }
                else if (cycle < 2.0f)
                {
                    animSprite.Position = new Vector2(size.X * 0.24f + Mathf.Sin(time * 44f) * 2.5f, center.Y);
                    PlaySpriteAnim("attack");
                }
                else if (cycle < 2.6f)
                {
                    float t = (cycle - 2.0f) / 0.6f;
                    animSprite.Position = new Vector2(Mathf.Lerp(size.X * 0.24f, size.X * 0.78f, t), center.Y);
                    PlaySpriteAnim("attack");
                }
                else
                {
                    float t = (cycle - 2.6f) / 1.8f;
                    animSprite.Position = new Vector2(Mathf.Lerp(size.X * 0.78f, size.X * 0.24f, t), center.Y);
                    PlaySpriteAnim("chase");
                }
                break;

            case EnemyBehavior.Ouros:
                animSprite.Visible = true;
                animSprite.Position = new Vector2(size.X * 0.24f, center.Y + Mathf.Sin(time * 2.3f) * 30f);
                PlaySpriteAnim(cycle > 1.6f && cycle < 2.4f ? "attack" : "chase");
                break;

            case EnemyBehavior.Paus:
                animSprite.Visible = true;
                animSprite.Position = new Vector2(center.X - 24f, center.Y + 6f);
                PlaySpriteAnim(cycle > 1.5f && cycle < 2.7f ? "esmagar" : "chase");
                break;

            case EnemyBehavior.Copas:
                // Invoca 3 Coraçõezinhos reais -> quando ela é derrotada no fim do ciclo, todos somem juntos!
                if (cycle < 3.4f)
                {
                    animSprite.Visible = true;
                    animSprite.Position = center + new Vector2(Mathf.Sin(time * 1.8f) * 20f, Mathf.Cos(time * 2.4f) * 8f);
                    animSprite.Modulate = cycle > 3.1f ? new Color(1f, 0.5f, 0.6f) : Colors.White;
                    PlaySpriteAnim(cycle > 1.1f && cycle < 2.0f ? "beijinho" : "chase");
                }
                else
                {
                    animSprite.Visible = false;
                }
                break;

            case EnemyBehavior.Rainha:
                animSprite.Visible = true;
                animSprite.Position = center + new Vector2(Mathf.Sin(time * 1.6f) * 40f, Mathf.Cos(time * 2.2f) * 10f);
                PlaySpriteAnim(cycle < 2.4f ? "attack" : "invocar");
                break;

            case EnemyBehavior.Rei:
                animSprite.Visible = true;
                if (cycle < 1.5f)
                {
                    animSprite.Position = center;
                    PlaySpriteAnim("cajado");
                }
                else if (cycle < 2.7f)
                {
                    float t = (cycle - 1.5f) / 1.2f;
                    animSprite.Position = new Vector2(Mathf.Lerp(size.X * 0.22f, size.X * 0.78f, t), center.Y);
                    PlaySpriteAnim("ombrada");
                }
                else if (cycle < 3.6f)
                {
                    animSprite.Position = new Vector2(size.X * 0.78f, center.Y);
                    PlaySpriteAnim("colisao");
                }
                else
                {
                    float t = (cycle - 3.6f) / 0.8f;
                    animSprite.Position = new Vector2(Mathf.Lerp(size.X * 0.78f, center.X, t), center.Y);
                    PlaySpriteAnim("chase");
                }
                break;

            case EnemyBehavior.MaquinaCacaNiquel:
                animSprite.Visible = true;
                animSprite.Position = center + new Vector2(0f, 4f);
                float mCycle = time % 6.4f;
                if (mCycle < 1.2f) PlaySpriteAnim("spin");
                else if (mCycle < 2.5f) PlaySpriteAnim("trans_espadas");
                else if (mCycle < 3.9f) PlaySpriteAnim("trans_bombas");
                else if (mCycle < 5.1f) PlaySpriteAnim("trans_fichas");
                else PlaySpriteAnim("trans_777");
                break;

            default:
                if (previewEnemy.Explodes)
                {
                    // Garrafa corre até o jogador -> pavio vermelho -> explode -> poça ácida!
                    if (cycle < 1.5f)
                    {
                        float t = cycle / 1.5f;
                        animSprite.Position = new Vector2(Mathf.Lerp(size.X * 0.20f, center.X + 18f, t), center.Y);
                        animSprite.Visible = true;
                        PlaySpriteAnim("chase");
                    }
                    else if (cycle < 2.15f)
                    {
                        animSprite.Position = new Vector2(center.X + 18f + Mathf.Sin(time * 55f) * 3f, center.Y);
                        animSprite.Visible = true;
                    }
                    else
                    {
                        animSprite.Visible = false;
                    }
                }
                else if (previewEnemy.SplitEnemy != null)
                {
                    // FICHONA: avança, perde HP, MORRE e SE DIVIDE em 3 Fichas reais!
                    if (cycle < 2.0f)
                    {
                        animSprite.Visible = true;
                        animSprite.Position = new Vector2(Mathf.Lerp(size.X * 0.28f, center.X, cycle / 2.0f), center.Y);
                        animSprite.Modulate = (cycle > 1.2f && ((int)(time * 18f) % 2 == 0)) ? new Color(1.4f, 1.4f, 1.4f) : Colors.White;
                        PlaySpriteAnim("chase");
                    }
                    else
                    {
                        animSprite.Visible = false;
                    }
                }
                else
                {
                    // Ficha flanqueando em arco ao redor do jogador real!
                    animSprite.Visible = true;
                    animSprite.Position = center + new Vector2(Mathf.Cos(time * 2.2f) * 72f, Mathf.Sin(time * 2.2f) * 44f);
                    PlaySpriteAnim("chase");
                }
                break;
        }
    }

    void TickWeaponPreview(float dt)
    {
        Vector2 size = Size.X > 10f ? Size : CustomMinimumSize;
        if (muzzleFlashTimer > 0f) muzzleFlashTimer = Mathf.Max(0f, muzzleFlashTimer - dt);

        // Respawn suave dos inimigos Ficha alvo
        for (int i = 0; i < weaponTargets.Length; i++)
        {
            if (weaponTargets[i].FlashTimer > 0f)
                weaponTargets[i].FlashTimer = Mathf.Max(0f, weaponTargets[i].FlashTimer - dt);
            if (weaponTargets[i].Hp <= 0f)
            {
                weaponTargets[i].RespawnTimer -= dt;
                if (weaponTargets[i].RespawnTimer <= 0f)
                    weaponTargets[i].Hp = weaponTargets[i].MaxHp;
            }
        }

        weaponFireTimer -= dt;
        float interval = Mathf.Clamp(previewWeapon.FireInterval, 0.11f, 0.85f);
        if (weaponFireTimer <= 0f)
        {
            weaponFireTimer = interval;
            muzzleFlashTimer = 0.07f;
            Vector2 muzzle = new Vector2(size.X * 0.25f, size.Y * 0.50f);
            int count = Mathf.Clamp(previewWeapon.ProjectilesPerShot, 1, 7);
            float spreadRad = Mathf.DegToRad(previewWeapon.SpreadAngle > 0f ? Mathf.Min(previewWeapon.SpreadAngle, 34f) : (count > 1 ? 26f : 0f));
            bool piercing = previewWeapon.PierceCount > 0;
            float speed = piercing ? 540f : 380f;

            for (int i = 0; i < count; i++)
            {
                float angle = count == 1
                    ? (previewWeapon.SpreadAngle > 0f ? Mathf.Sin(time * 17f + i) * spreadRad * 0.25f : 0f)
                    : Mathf.Lerp(-spreadRad * 0.5f, spreadRad * 0.5f, (float)i / (count - 1));
                Vector2 dir = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                projectiles.Add(new MiniProj
                {
                    Pos = muzzle,
                    Vel = dir * speed,
                    Life = 0f,
                    MaxLife = 1.0f,
                    PierceLeft = previewWeapon.PierceCount,
                    HitMask = 0,
                });
            }
        }

        // Move balas e testa impacto real contra as 3 Fichas alvo
        for (int i = projectiles.Count - 1; i >= 0; i--)
        {
            var p = projectiles[i];
            p.Pos += p.Vel * dt;
            p.Life += dt;
            bool destroy = p.Life >= p.MaxLife || p.Pos.X > size.X - 8f;

            if (!destroy)
            {
                for (int t = 0; t < weaponTargets.Length; t++)
                {
                    if (weaponTargets[t].Hp <= 0f || (p.HitMask & (1 << t)) != 0) continue;
                    Vector2 tPos = new Vector2(size.X * weaponTargets[t].BasePos.X, size.Y * weaponTargets[t].BasePos.Y + Mathf.Sin(time * 3f + t * 2f) * 6f);
                    if (p.Pos.DistanceSquaredTo(tPos) <= 22f * 22f)
                    {
                        p.HitMask |= 1 << t;
                        weaponTargets[t].Hp = Mathf.Max(0f, weaponTargets[t].Hp - previewWeapon.BaseDamage);
                        weaponTargets[t].FlashTimer = 0.08f;
                        if (weaponTargets[t].Hp <= 0f) weaponTargets[t].RespawnTimer = 0.9f;

                        if (p.PierceLeft > 0) p.PierceLeft--;
                        else { destroy = true; break; }
                    }
                }
            }

            if (destroy) projectiles.RemoveAt(i);
            else projectiles[i] = p;
        }
    }

    public override void _Draw()
    {
        Vector2 size = Size.X > 10f ? Size : CustomMinimumSize;
        Vector2 center = size * 0.5f;

        DrawStageBackdrop(size, center);

        if (currentEntry == null || currentState == CodexUnlockState.Locked)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * 3.2f);
            DrawCircle(center, 48f + pulse * 6f, new Color(0.55f, 0.32f, 0.92f, 0.22f + pulse * 0.10f));
            DrawArc(center, 52f, 0f, Mathf.Tau, 40, new Color(0.66f, 0.44f, 1.0f, 0.55f), 2.5f, true);
            DrawString(CasinoUiTheme.HeavyFont, center + new Vector2(-18f, 22f), "?",
                HorizontalAlignment.Center, 36f, 64, new Color(0.76f, 0.66f, 0.96f));
            return;
        }

        if (currentState == CodexUnlockState.Seen)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(time * 2.5f);
            DrawCircle(center, 66f + pulse * 4f, new Color(0.45f, 0.82f, 1.00f, 0.24f));
            DrawCircle(center, 48f, new Color(0.75f, 0.58f, 1.00f, 0.42f));
            DrawCircle(center, 34f, new Color(0.92f, 0.86f, 1.00f, 0.38f));
            if (staticIcon != null)
            {
                Vector2 iconSize = FitBox(staticIcon.GetSize(), new Vector2(116f, 116f));
                DrawTextureRect(staticIcon, new Rect2(center - iconSize * 0.5f, iconSize), false, new Color(0.05f, 0.03f, 0.10f, 0.96f));
            }
            return;
        }

        if (previewEvolution != WeaponEvolutionId.None)
            DrawEvolutionDemo(size, center);
        else if (previewEnemy != null)
            DrawEnemyEffects(size, center);
        else if (previewWeapon != null)
            DrawWeaponDemo(size, center);
        else
            DrawIconShowcase(size, center);
    }

    void DrawStageBackdrop(Vector2 size, Vector2 center)
    {
        bool isEvo = currentState == CodexUnlockState.Unlocked && previewEvolution != WeaponEvolutionId.None;
        Color baseBg = isEvo
            ? new Color(0.04f, 0.08f, 0.18f, 0.97f)
            : currentState == CodexUnlockState.Unlocked
                ? new Color(0.16f, 0.04f, 0.12f, 0.96f)
                : new Color(0.10f, 0.04f, 0.19f, 0.96f);
        DrawRect(new Rect2(Vector2.Zero, size), baseBg);

        Color gridCol = isEvo
            ? new Color(0.14f, 0.44f, 0.72f, 0.24f)
            : currentState == CodexUnlockState.Unlocked
                ? new Color(0.32f, 0.08f, 0.20f, 0.38f)
                : new Color(0.28f, 0.16f, 0.44f, 0.30f);
        const float step = 28f;
        for (float x = -size.Y; x < size.X + size.Y; x += step)
        {
            DrawLine(new Vector2(x, 0f), new Vector2(x + size.Y * 0.5f, size.Y), gridCol, 1.2f);
            DrawLine(new Vector2(x, size.Y), new Vector2(x + size.Y * 0.5f, 0f), gridCol, 1.2f);
        }

        if (isEvo)
        {
            DrawRect(new Rect2(center.X - 44f, 0f, 88f, size.Y), new Color(0.10f, 0.34f, 0.58f, 0.22f));
            DrawCircle(center, 82f, new Color(WeaponEvolutionCatalog.DiamondColor, 0.09f));
        }
        else if (currentState == CodexUnlockState.Unlocked)
        {
            DrawRect(new Rect2(center.X - 38f, 0f, 76f, size.Y), new Color(0.10f, 0.16f, 0.38f, 0.42f));
            DrawCircle(center, 74f, new Color(1f, 0.84f, 0.22f, 0.07f));
        }
    }

    void DrawMiniPlayer(Vector2 pos, float scale = 1.6f)
    {
        var tex = FrameAt(playerFrames, 6f);
        if (tex == null) return;
        Vector2 sz = tex.GetSize() * scale;
        DrawTextureRect(tex, new Rect2(pos - sz * 0.5f, sz), false, Colors.White);
    }

    void DrawMiniHpBar(Vector2 pos, float w, float frac, Color fillColor, Color borderColor)
    {
        var bg = new Rect2(pos.X - w * 0.5f, pos.Y, w, 5.5f);
        DrawRect(bg.Grow(1f), new Color(0.02f, 0.01f, 0.05f, 0.92f));
        DrawRect(bg, new Color(0.10f, 0.04f, 0.16f, 0.95f));
        if (frac > 0.01f)
            DrawRect(new Rect2(bg.Position.X + 1f, bg.Position.Y + 1f, (w - 2f) * Mathf.Clamp(frac, 0f, 1f), 3.5f), fillColor);
        DrawRect(bg, borderColor, filled: false, width: 1.0f);
    }

    void DrawEnemyEffects(Vector2 size, Vector2 center)
    {
        float cycle = time % 4.4f;

        if (currentEntry.Id == CodexCatalog.GoldenVariantId)
        {
            if (cycle < 2.6f)
            {
                Vector2 pos = animSprite.Position;
                float pulse = 0.5f + 0.5f * Mathf.Sin(time * 5f);
                DrawCircle(pos, 36f + pulse * 8f, new Color(1f, 0.84f, 0.18f, 0.22f));
                DrawArc(pos, 40f + pulse * 6f, 0f, Mathf.Tau, 32, CasinoUiTheme.GoldBright, 2.5f, true);
                float hpFrac = cycle < 1.5f ? 1f : Mathf.Clamp(1f - (cycle - 1.5f) / 1.0f, 0.05f, 1f);
                DrawMiniHpBar(new Vector2(pos.X, pos.Y - 46f), 54f, hpFrac, CasinoUiTheme.Gold, CasinoUiTheme.GoldBright);
            }
            else
            {
                // Pop dourado + Ficha Dourada real voando até o jogador!
                float t = (cycle - 2.6f) / 1.8f;
                Vector2 playerPos = new Vector2(size.X * 0.22f, center.Y + 4f);
                DrawMiniPlayer(playerPos, 1.5f);
                if (t < 0.35f)
                    DrawArc(center, 16f + t * 140f, 0f, Mathf.Tau, 28, new Color(1f, 0.88f, 0.22f, 1f - t / 0.35f), 4f, true);
                Vector2 chipPos = center.Lerp(playerPos, Mathf.Clamp((t - 0.25f) / 0.65f, 0f, 1f));
                if (goldenChipTex != null && t < 0.92f)
                    DrawTextureRect(goldenChipTex, new Rect2(chipPos - new Vector2(18f, 18f), new Vector2(36f, 36f)), false, Colors.White);
            }
            return;
        }

        switch (previewEnemy.Behavior)
        {
            case EnemyBehavior.Espadas:
                DrawMiniPlayer(new Vector2(size.X * 0.80f, center.Y), 1.45f);
                if (cycle >= 1.3f && cycle < 2.0f)
                {
                    float alpha = 0.28f + 0.30f * Mathf.Sin(time * 24f);
                    DrawRect(new Rect2(size.X * 0.24f, center.Y - 14f, size.X * 0.58f, 28f), new Color(1f, 0.16f, 0.24f, alpha));
                    DrawLine(new Vector2(size.X * 0.24f, center.Y), new Vector2(size.X * 0.82f, center.Y), new Color(1f, 0.45f, 0.45f, 0.9f), 2f);
                }
                else if (cycle >= 2.0f && cycle < 2.6f)
                {
                    DrawLine(new Vector2(size.X * 0.24f, center.Y), animSprite.Position, new Color(1f, 0.35f, 0.45f, 0.72f), 6f, true);
                }
                break;

            case EnemyBehavior.Ouros:
                DrawMiniPlayer(new Vector2(size.X * 0.82f, center.Y), 1.45f);
                for (int k = 0; k < 3; k++)
                {
                    float pt = (time + k * 0.65f) % 1.95f;
                    float x = Mathf.Lerp(animSprite.Position.X + 24f, size.X * 0.80f, pt / 1.95f);
                    Vector2 p = new Vector2(x, Mathf.Lerp(animSprite.Position.Y, center.Y, pt / 1.95f));
                    Vector2[] diamond = { p + new Vector2(0, -7), p + new Vector2(7, 0), p + new Vector2(0, 7), p + new Vector2(-7, 0) };
                    DrawColoredPolygon(diamond, new Color(1f, 0.28f, 0.38f));
                    DrawPolyline(new[] { diamond[0], diamond[1], diamond[2], diamond[3], diamond[0] }, Colors.White, 1.5f, true);
                }
                break;

            case EnemyBehavior.Paus:
                Vector2 slamCenter = animSprite.Position + new Vector2(48f, 6f);
                DrawMiniPlayer(slamCenter + new Vector2(46f, 0f), 1.45f);
                if (cycle > 1.1f && cycle < 2.2f)
                {
                    float fill = (cycle - 1.1f) / 1.1f;
                    DrawCircle(slamCenter, 54f, new Color(1f, 0.18f, 0.22f, 0.18f));
                    DrawCircle(slamCenter, 54f * fill, new Color(1f, 0.24f, 0.28f, 0.32f));
                    DrawArc(slamCenter, 54f, 0f, Mathf.Tau, 32, new Color(1f, 0.35f, 0.35f, 0.9f), 2.2f, true);
                }
                else if (cycle >= 2.2f && cycle < 2.8f)
                {
                    float t = (cycle - 2.2f) / 0.6f;
                    DrawArc(slamCenter, Mathf.Lerp(16f, 70f, t), 0f, Mathf.Tau, 32, new Color(1f, 0.85f, 0.25f, 1f - t), 5f * (1f - t), true);
                }
                break;

            case EnemyBehavior.Copas:
                var heartFrame = FrameAt(coracaoFrames, 10f);
                if (cycle < 3.4f)
                {
                    for (int i = 0; i < 3; i++)
                    {
                        float ang = time * 2.4f + i * Mathf.Tau / 3f;
                        Vector2 hp = animSprite.Position + new Vector2(Mathf.Cos(ang) * 68f, Mathf.Sin(ang) * 38f);
                        if (heartFrame != null)
                            DrawTextureRect(heartFrame, new Rect2(hp - new Vector2(18f, 18f), new Vector2(36f, 36f)), false, Colors.White);
                    }
                }
                else
                {
                    // Ao cair, os Coraçõezinhos somem em anéis rosa junto com ela!
                    float t = (cycle - 3.4f) / 1.0f;
                    DrawArc(center, 18f + t * 72f, 0f, Mathf.Tau, 28, new Color(1f, 0.35f, 0.68f, 1f - t), 4f, true);
                }
                break;

            case EnemyBehavior.Rainha:
                if (cycle >= 2.4f)
                {
                    // Trava de Fase 50% (escudo dourado invulnerável!)
                    DrawCircle(animSprite.Position, 48f, new Color(1f, 0.84f, 0.22f, 0.16f));
                    DrawArc(animSprite.Position, 50f, 0f, Mathf.Tau, 36, CasinoUiTheme.GoldBright, 3.5f, true);
                }
                for (int i = 0; i < 8; i++)
                {
                    float ang = time * 2.0f + i * Mathf.Tau / 8f;
                    float dist = 36f + ((time * 75f + i * 18f) % 86f);
                    Vector2 cp = animSprite.Position + new Vector2(Mathf.Cos(ang) * dist, Mathf.Sin(ang) * dist * 0.62f);
                    DrawRect(new Rect2(cp - new Vector2(5f, 7f), new Vector2(10f, 14f)), Colors.White);
                    DrawCircle(cp, 2.5f, i % 2 == 0 ? CasinoUiTheme.Crimson : new Color(0.12f, 0.10f, 0.16f));
                }
                break;

            case EnemyBehavior.Rei:
                if (cycle < 1.5f)
                {
                    float t = cycle / 1.5f;
                    DrawArc(animSprite.Position, Mathf.Lerp(18f, 76f, t), 0f, Mathf.Tau, 32, new Color(1f, 0.62f, 0.16f, 1f - t), 5f, true);
                }
                else if (cycle < 2.7f)
                {
                    DrawLine(new Vector2(size.X * 0.22f, center.Y), animSprite.Position, new Color(1f, 0.80f, 0.22f, 0.55f), 10f, true);
                }
                else if (cycle < 3.6f)
                {
                    // Estrelas de atordoamento/vulnerabilidade após bater na parede!
                    for (int i = 0; i < 3; i++)
                    {
                        float a = time * 6f + i * Mathf.Tau / 3f;
                        Vector2 sp = animSprite.Position + new Vector2(Mathf.Cos(a) * 24f, -44f + Mathf.Sin(a) * 6f);
                        DrawCircle(sp, 4f, CasinoUiTheme.GoldBright);
                    }
                }
                break;

            case EnemyBehavior.MaquinaCacaNiquel:
                float mCycle = time % 6.4f;
                if (mCycle >= 1.2f && mCycle < 2.5f)
                {
                    float t = (mCycle - 1.2f) / 1.3f;
                    for (int i = 0; i < 8; i++)
                    {
                        float ang = i * Mathf.Tau / 8f;
                        Vector2 p = center + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (32f + t * 88f);
                        DrawCircle(p, 5.5f, CasinoUiTheme.Cyan);
                    }
                }
                else if (mCycle >= 2.5f && mCycle < 3.9f)
                {
                    float t = (mCycle - 2.5f) / 1.4f;
                    Vector2[] bombs = { center + new Vector2(-92f, -24f), center + new Vector2(96f, 22f), center + new Vector2(-72f, 38f) };
                    foreach (var b in bombs)
                    {
                        DrawCircle(b, 26f, t < 0.65f ? new Color(1f, 0.25f, 0.18f, 0.25f + 0.3f * t) : new Color(0.30f, 0.94f, 0.42f, 0.35f));
                        DrawArc(b, 26f, 0f, Mathf.Tau, 24, t < 0.65f ? CasinoUiTheme.Crimson : CasinoUiTheme.Emerald, 2f, true);
                    }
                }
                else if (mCycle >= 3.9f && mCycle < 5.1f)
                {
                    var fTex = FrameAt(fichaFrames, 8f);
                    float t = (mCycle - 3.9f) / 1.2f;
                    if (fTex != null)
                    {
                        DrawTextureRect(fTex, new Rect2(center + new Vector2(-52f - t * 44f, 10f) - new Vector2(20f, 20f), new Vector2(40f, 40f)), false, Colors.White);
                        DrawTextureRect(fTex, new Rect2(center + new Vector2(52f + t * 44f, 10f) - new Vector2(20f, 20f), new Vector2(40f, 40f)), false, Colors.White);
                    }
                }
                else if (mCycle >= 5.1f)
                {
                    float t = (mCycle - 5.1f) / 1.3f;
                    DrawArc(center, 34f + t * 66f, 0f, Mathf.Tau, 36, new Color(1f, 0.86f, 0.22f, 1f - t), 6f, true);
                    DrawArc(center, 46f, 0f, Mathf.Tau, 32, CasinoUiTheme.GoldBright, 3f, true);
                }
                break;

            default:
                if (previewEnemy.Explodes)
                {
                    Vector2 targetPos = new Vector2(center.X + 46f, center.Y);
                    DrawMiniPlayer(targetPos, 1.45f);
                    if (cycle >= 1.5f && cycle < 2.15f)
                    {
                        float f = (cycle - 1.5f) / 0.65f;
                        DrawCircle(new Vector2(center.X + 18f, center.Y), 46f * f, new Color(1f, 0.22f, 0.20f, 0.38f));
                        DrawArc(new Vector2(center.X + 18f, center.Y), 46f, 0f, Mathf.Tau, 28, CasinoUiTheme.Crimson, 2.5f, true);
                    }
                    else if (cycle >= 2.15f)
                    {
                        float t = (cycle - 2.15f) / 2.25f;
                        Vector2 pCenter = new Vector2(center.X + 18f, center.Y);
                        if (t < 0.22f)
                            DrawArc(pCenter, 16f + (t / 0.22f) * 52f, 0f, Mathf.Tau, 28, new Color(1f, 0.62f, 0.16f, 1f - t / 0.22f), 5f, true);
                        DrawCircle(pCenter, 52f, new Color(0.32f, 0.94f, 0.42f, 0.34f * (1f - t * 0.35f)));
                        DrawArc(pCenter, 52f, 0f, Mathf.Tau, 28, new Color(0.55f, 1f, 0.55f, 0.78f * (1f - t * 0.35f)), 2.5f, true);
                    }
                }
                else if (previewEnemy.SplitEnemy != null)
                {
                    // FICHONA: mostra HP caindo -> explosão de Troco -> 3 Fichas REAIS se espalhando!
                    if (cycle < 2.0f)
                    {
                        float hpFrac = cycle < 0.6f ? 1f : Mathf.Clamp(1f - (cycle - 0.6f) / 1.4f, 0.04f, 1f);
                        DrawMiniHpBar(new Vector2(animSprite.Position.X, animSprite.Position.Y - 52f), 64f, hpFrac, CasinoUiTheme.Emerald, Colors.White);
                    }
                    else
                    {
                        float t = (cycle - 2.0f) / 2.4f;
                        if (t < 0.28f)
                            DrawArc(center, 18f + (t / 0.28f) * 68f, 0f, Mathf.Tau, 32, new Color(1f, 0.82f, 0.24f, 1f - t / 0.28f), 5f, true);
                        var fTex = FrameAt(fichaFrames, 9f);
                        Vector2[] dirs = { new Vector2(-1f, -0.55f), new Vector2(1f, -0.45f), new Vector2(0.15f, 0.85f) };
                        for (int i = 0; i < 3; i++)
                        {
                            Vector2 p = center + dirs[i].Normalized() * (18f + Mathf.Min(t * 90f, 68f));
                            p.Y += Mathf.Sin(time * 5f + i * 2f) * 4f;
                            if (fTex != null)
                                DrawTextureRect(fTex, new Rect2(p - new Vector2(22f, 22f), new Vector2(44f, 44f)), false, Colors.White);
                        }
                    }
                }
                else
                {
                    // Ficha flanqueando o personagem real no centro!
                    DrawMiniPlayer(center, 1.55f);
                }
                break;
        }
    }

    void DrawWeaponDemo(Vector2 size, Vector2 center)
    {
        if (previewWeapon.Behavior != WeaponData.WeaponBehavior.Ballistic)
        {
            DrawNonBallisticWeaponDemo(size, center, previewWeapon.Behavior);
            return;
        }

        // Personagem do jogador real à esquerda segurando a arma real do jogo!
        float recoil = Mathf.Clamp(weaponFireTimer / Mathf.Max(0.1f, previewWeapon.FireInterval), 0f, 1f);
        float kickX = recoil > 0.78f ? -4.5f * ((recoil - 0.78f) / 0.22f) : 0f;
        Vector2 playerPos = new Vector2(size.X * 0.14f, center.Y);
        DrawMiniPlayer(playerPos, 1.95f);

        Vector2 gunPos = playerPos + new Vector2(36f + kickX, 2f);
        Texture2D gunTex = previewWeapon.WeaponSprite ?? staticIcon;
        if (gunTex != null)
        {
            Vector2 gSize = FitBox(gunTex.GetSize(), new Vector2(54f, 34f));
            DrawTextureRect(gunTex, new Rect2(gunPos - gSize * 0.5f, gSize), false, Colors.White);
        }
        if (muzzleFlashTimer > 0f)
        {
            Vector2 tip = gunPos + new Vector2(26f, -2f);
            DrawCircle(tip, 8f, new Color(1f, 0.92f, 0.45f, 0.90f));
            DrawCircle(tip, 4f, Colors.White);
        }

        // 3 inimigos Ficha reais à direita com barra de HP e flash de dano!
        var fTex = FrameAt(fichaFrames, 8f);
        for (int i = 0; i < weaponTargets.Length; i++)
        {
            var tgt = weaponTargets[i];
            Vector2 tPos = new Vector2(size.X * tgt.BasePos.X, size.Y * tgt.BasePos.Y + Mathf.Sin(time * 3f + i * 2f) * 6f);
            if (tgt.Hp <= 0f)
            {
                float pop = Mathf.Clamp(1f - tgt.RespawnTimer / 0.9f, 0f, 1f);
                if (pop < 0.4f)
                    DrawArc(tPos, 10f + pop * 60f, 0f, Mathf.Tau, 20, new Color(1f, 0.85f, 0.25f, 1f - pop / 0.4f), 3f, true);
                continue;
            }
            if (fTex != null)
            {
                Color tint = tgt.FlashTimer > 0f ? new Color(2.0f, 2.0f, 2.0f, 1f) : Colors.White;
                DrawTextureRect(fTex, new Rect2(tPos - new Vector2(24f, 24f), new Vector2(48f, 48f)), false, tint);
            }
            if (tgt.Hp < tgt.MaxHp)
            {
                float frac = tgt.Hp / tgt.MaxHp;
                DrawMiniHpBar(new Vector2(tPos.X, tPos.Y - 30f), 40f, frac, frac <= 0.30f ? CasinoUiTheme.Crimson : CasinoUiTheme.Emerald, Colors.White);
            }
        }

        // Balas REAIS do jogo (recorte de WeaponData.ProjectileSheet)!
        for (int i = 0; i < projectiles.Count; i++)
        {
            var p = projectiles[i];
            if (realBulletTex != null)
            {
                float sc = Mathf.Clamp(previewWeapon.ProjectileScale * 0.72f, 2.6f, 5.2f);
                Vector2 bSize = realBulletTex.Region.Size * sc;
                DrawSetTransform(p.Pos, p.Vel.Angle(), Vector2.One);
                DrawTextureRect(realBulletTex, new Rect2(-bSize * 0.5f, bSize), false, Colors.White);
                DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
            }
            else
            {
                Color col = previewWeapon.ProjectileColor.A > 0.1f ? previewWeapon.ProjectileColor : CasinoUiTheme.Cyan;
                DrawCircle(p.Pos, 4.5f, col);
            }
        }
    }

    void DrawIconShowcase(Vector2 size, Vector2 center)
    {
        Color accent = currentEntry.Category == CodexCategory.Passives ? CasinoUiTheme.PurpleAccent : CasinoUiTheme.Gold;
        float pulse = 0.5f + 0.5f * Mathf.Sin(time * 3.0f);

        DrawCircle(center, 62f + pulse * 6f, new Color(accent.R, accent.G, accent.B, 0.18f));
        DrawArc(center, 66f, time * 1.1f, time * 1.1f + Mathf.Pi * 1.4f, 36, accent, 3f, true);
        DrawArc(center, 54f, -time * 1.5f, -time * 1.5f + Mathf.Pi * 1.1f, 32, CasinoUiTheme.Cyan, 2f, true);

        for (int i = 0; i < 6; i++)
        {
            float ang = time * 1.6f + i * Mathf.Tau / 6f;
            Vector2 sp = center + new Vector2(Mathf.Cos(ang) * 74f, Mathf.Sin(ang) * 46f);
            DrawCircle(sp, 3.2f + (i % 2) * 1.4f, i % 2 == 0 ? CasinoUiTheme.GoldBright : CasinoUiTheme.Cyan);
        }

        if (staticIcon != null)
        {
            float bobY = Mathf.Sin(time * 2.8f) * 5f;
            Vector2 iSize = FitBox(staticIcon.GetSize(), new Vector2(114f, 114f));
            DrawTextureRect(staticIcon, new Rect2(center + new Vector2(0f, bobY) - iSize * 0.5f, iSize), false, currentEntry.IconTint);
        }
    }

    // ---------- Palco animado ao vivo 60 FPS para as 5 Armas Não-Balísticas (#110/#111/#116) ----------

    void DrawNonBallisticWeaponDemo(Vector2 size, Vector2 center, WeaponData.WeaponBehavior behavior)
    {
        Vector2 playerPos = new Vector2(size.X * 0.14f, center.Y + 4f);
        Vector2 muzzle = playerPos + new Vector2(54f, 0f);
        DrawMiniPlayer(playerPos, 1.90f);

        switch (behavior)
        {
            case WeaponData.WeaponBehavior.ExplosiveLob:
            {
                float c = time % 1.85f;
                Vector2 impact = new Vector2(size.X * 0.66f, center.Y + 4f);
                bool boom = c >= 0.78f && c < 1.25f;
                DrawMiniFichaTarget(impact + new Vector2(-28f, -20f), boom ? 0.25f : 0.85f, boom);
                DrawMiniFichaTarget(impact + new Vector2(30f, -14f), boom ? 0.25f : 0.85f, boom);
                DrawMiniFichaTarget(impact + new Vector2(4f, 28f), boom ? 0.25f : 0.85f, boom);
                if (c < 0.78f)
                {
                    float t = c / 0.78f;
                    Vector2 bp = muzzle.Lerp(impact, t) + new Vector2(0f, -Mathf.Sin(t * Mathf.Pi) * 26f);
                    DrawCasinoBomb(bp, 8.5f, isGranada: false, elapsedTime: time);
                }
                else if (c < 1.45f)
                {
                    float bt = (c - 0.78f) / 0.67f;
                    DrawCircle(impact, 16f + bt * 52f, new Color(1f, 0.48f, 0.12f, 0.34f * (1f - bt)));
                    DrawArc(impact, 16f + bt * 62f, 0f, Mathf.Tau, 28, new Color(1f, 0.84f, 0.24f, 1f - bt), 4.5f * (1f - bt), true);
                }
                break;
            }

            case WeaponData.WeaponBehavior.Mine:
            {
                float c = time % 2.15f;
                Vector2 minePos = new Vector2(size.X * 0.56f, center.Y + 6f);
                bool boom = c >= 1.38f;
                float walk = Mathf.Clamp(c / 1.38f, 0f, 1f);
                Vector2 f0 = new Vector2(size.X * 0.84f, center.Y - 12f).Lerp(minePos + new Vector2(18f, -6f), walk);
                Vector2 f1 = new Vector2(size.X * 0.88f, center.Y + 26f).Lerp(minePos + new Vector2(28f, 14f), walk);
                if (!boom)
                {
                    DrawArc(minePos, 38f, 0f, Mathf.Tau, 24, new Color(1f, 0.78f, 0.28f, 0.24f), 1.5f, true);
                    DrawCasinoPokerChipMine(minePos, isMagnetic: false, armed: c > 0.25f, elapsedTime: time);
                }
                else
                {
                    float bt = (c - 1.38f) / 0.77f;
                    DrawCircle(minePos, 14f + bt * 50f, new Color(1f, 0.44f, 0.18f, 0.32f * (1f - bt)));
                    DrawArc(minePos, 14f + bt * 58f, 0f, Mathf.Tau, 26, new Color(1f, 0.84f, 0.26f, 1f - bt), 4f * (1f - bt), true);
                }
                DrawMiniFichaTarget(f0, boom ? 0.32f : 0.90f, boom && c < 1.62f);
                DrawMiniFichaTarget(f1, boom ? 0.45f : 0.90f, boom && c < 1.62f);
                break;
            }

            case WeaponData.WeaponBehavior.HazardLob:
            {
                float c = time % 2.45f;
                Vector2 puddleCenter = new Vector2(size.X * 0.58f, center.Y + 10f);
                if (c < 0.48f)
                {
                    float t = c / 0.48f;
                    Vector2 bp = muzzle.Lerp(puddleCenter, t) + new Vector2(0f, -Mathf.Sin(t * Mathf.Pi) * 24f);
                    DrawCocktailBottle(bp, isHouseDrink: false, elapsedTime: time);
                    DrawMiniFichaTarget(puddleCenter + new Vector2(-18f, -6f), 1.0f);
                    DrawMiniFichaTarget(puddleCenter + new Vector2(24f, 8f), 1.0f);
                }
                else
                {
                    float pt = (c - 0.48f) / 1.97f;
                    DrawOrganicCocktailPuddle(puddleCenter, 52f, isHouseDrink: false, elapsedTime: time);
                    bool tickFlash = ((int)(pt * 8f) % 2) == 0 && ((pt * 8f) % 1f) < 0.22f;
                    DrawMiniFichaTarget(puddleCenter + new Vector2(-18f, -6f), 1f - pt * 0.55f, tickFlash);
                    DrawMiniFichaTarget(puddleCenter + new Vector2(24f, 8f), 1f - pt * 0.48f, tickFlash);
                }
                break;
            }

            case WeaponData.WeaponBehavior.Boomerang:
            {
                float c = time % 1.65f;
                Vector2 farPos = new Vector2(size.X * 0.78f, center.Y + 4f);
                float half = c < 0.82f ? c / 0.82f : 1f - (c - 0.82f) / 0.83f;
                Vector2 bagPos = muzzle.Lerp(farPos, half);
                DrawMiniFichaTarget(new Vector2(size.X * 0.46f, center.Y + 4f), 0.65f, Mathf.Abs(bagPos.X - size.X * 0.46f) < 20f);
                DrawMiniFichaTarget(new Vector2(size.X * 0.68f, center.Y + 4f), 0.65f, Mathf.Abs(bagPos.X - size.X * 0.68f) < 20f);
                DrawVipHandbag(bagPos, time * 11f, evolved: false);
                break;
            }

            case WeaponData.WeaponBehavior.MeleeArc:
            {
                float c = time % 0.95f;
                Vector2 close0 = new Vector2(size.X * 0.34f, center.Y - 12f);
                Vector2 close1 = new Vector2(size.X * 0.37f, center.Y + 18f);
                bool hit = c < 0.22f;
                float push = hit ? (c / 0.22f) * 14f : Mathf.Max(0f, 14f * (1f - (c - 0.22f) / 0.40f));
                DrawMiniFichaTarget(close0 + new Vector2(push, 0f), hit ? 0.45f : 0.78f, hit);
                DrawMiniFichaTarget(close1 + new Vector2(push, 0f), hit ? 0.50f : 0.82f, hit);
                if (c < 0.26f)
                {
                    float mt = c / 0.26f;
                    DrawCrescentArc(playerPos + new Vector2(18f, 0f), 66f, 0f, 0.98f, 14f * (1f - mt * 0.4f),
                        new Color(1f, 0.84f, 0.26f, 0.92f * (1f - mt)));
                    DrawCrescentArc(playerPos + new Vector2(18f, 0f), 64f, 0f, 0.86f, 6f * (1f - mt * 0.4f),
                        new Color(1f, 0.98f, 0.88f, 1f - mt));
                }
                break;
            }
        }
    }

    // ---------- Helpers artísticos compartilhados (estética Cassino AAA da #114/#115) ----------

    void DrawFourPointStar(Vector2 c, float r, Color outer, Color inner)
    {
        float thin = r * 0.25f;
        DrawColoredPolygon(new[]
        {
            c + new Vector2(0f, -r), c + new Vector2(thin, -thin),
            c + new Vector2(r, 0f),  c + new Vector2(thin, thin),
            c + new Vector2(0f, r),  c + new Vector2(-thin, thin),
            c + new Vector2(-r, 0f), c + new Vector2(-thin, -thin),
        }, outer);
        DrawCircle(c, r * 0.24f, inner);
    }

    void DrawDiamondMark(Vector2 c, float rx, float ry, Color col)
    {
        DrawColoredPolygon(new[]
        {
            c + new Vector2(rx, 0f),
            c + new Vector2(0f, ry),
            c + new Vector2(-rx, 0f),
            c + new Vector2(0f, -ry),
        }, col);
    }

    void DrawCrescentArc(Vector2 center, float r, float angle, float halfArc, float maxThick, Color col)
    {
        const int segs = 14;
        var poly = new Vector2[(segs + 1) * 2];
        for (int i = 0; i <= segs; i++)
        {
            float frac = (float)i / segs;
            float a = angle - halfArc + frac * halfArc * 2f;
            float thick = maxThick * Mathf.Sin(frac * Mathf.Pi);
            Vector2 n = Vector2.FromAngle(a);
            poly[i] = center + n * (r + thick * 0.5f);
            poly[(segs + 1) * 2 - 1 - i] = center + n * Mathf.Max(2f, r - thick * 0.5f);
        }
        DrawColoredPolygon(poly, col);
    }

    void DrawCasinoBomb(Vector2 pos, float r, bool isGranada, float elapsedTime)
    {
        DrawCircle(pos, r + 1.8f, new Color(0.05f, 0.03f, 0.07f, 0.95f));
        DrawCircle(pos, r, isGranada ? new Color(0.24f, 0.10f, 0.16f) : new Color(0.18f, 0.16f, 0.22f));
        if (isGranada)
        {
            DrawRect(new Rect2(pos.X - r + 1f, pos.Y - 2.4f, (r - 1f) * 2f, 4.8f), new Color(0.92f, 0.18f, 0.28f));
            DrawArc(pos, r - 0.8f, 0f, Mathf.Tau, 18, new Color(1f, 0.82f, 0.24f), 1.8f, true);
        }
        else
        {
            DrawArc(pos, r - 1f, 0f, Mathf.Tau, 16, new Color(0.88f, 0.70f, 0.24f, 0.85f), 1.4f, true);
        }
        DrawCircle(pos + new Vector2(-2.6f, -2.6f), 2.3f, new Color(1f, 1f, 1f, 0.42f));
        DrawLine(pos + new Vector2(0f, -r), pos + new Vector2(4.5f, -r - 4.5f), new Color(0.90f, 0.78f, 0.56f), 2.0f, true);
        float spark = 0.8f + 0.35f * Mathf.Sin(elapsedTime * 42f);
        Vector2 tip = pos + new Vector2(5f, -r - 5f);
        DrawFourPointStar(tip, (isGranada ? 6.2f : 5.0f) * spark, new Color(1f, 0.52f, 0.12f), new Color(1f, 0.96f, 0.62f));
    }

    void DrawCasinoPokerChipMine(Vector2 pos, bool isMagnetic, bool armed, float elapsedTime)
    {
        float chipR = isMagnetic ? 13.5f : 11.5f;
        int notches = isMagnetic ? 8 : 6;
        Color bodyCol = isMagnetic
            ? (armed ? new Color(0.14f, 0.08f, 0.18f) : new Color(0.28f, 0.16f, 0.12f))
            : (armed ? new Color(0.82f, 0.16f, 0.22f) : new Color(0.76f, 0.44f, 0.12f));
        Color notchCol = isMagnetic ? new Color(1f, 0.84f, 0.28f) : new Color(0.98f, 0.94f, 0.84f);

        DrawCircle(pos, chipR + 1.6f, new Color(0.04f, 0.02f, 0.06f, 0.95f));
        DrawCircle(pos, chipR, bodyCol);
        for (int n = 0; n < notches; n++)
        {
            float a = n * (Mathf.Tau / notches) + (isMagnetic ? elapsedTime * 1.1f : 0f);
            Vector2 d = Vector2.FromAngle(a);
            DrawLine(pos + d * (chipR - 3.6f), pos + d * (chipR - 0.5f), notchCol, 2.8f, true);
        }
        DrawArc(pos, chipR - 4.2f, 0f, Mathf.Tau, 22, new Color(1f, 0.84f, 0.30f, 0.92f), 1.5f, true);
        DrawCircle(pos, chipR - 5.4f, isMagnetic ? new Color(0.32f, 0.08f, 0.22f) : new Color(0.22f, 0.06f, 0.10f));
        float pulse = 0.55f + 0.45f * Mathf.Sin(elapsedTime * 11f);
        DrawCircle(pos, (isMagnetic ? 4.4f : 3.6f) * (0.85f + 0.2f * pulse),
            isMagnetic ? new Color(1f, 0.84f, 0.26f) : new Color(1f, 0.32f, 0.22f));
        DrawCircle(pos, 1.9f, new Color(1f, 0.98f, 0.86f, 0.95f));
    }

    void DrawCocktailBottle(Vector2 pos, bool isHouseDrink, float elapsedTime)
    {
        DrawSetTransform(pos, elapsedTime * 12f, Vector2.One);
        DrawCircle(Vector2.Zero, isHouseDrink ? 9.5f : 8f, new Color(0.06f, 0.04f, 0.08f, 0.92f));
        DrawRect(new Rect2(-5f, -3f, 10f, 10f), isHouseDrink ? new Color(0.16f, 0.94f, 0.72f) : new Color(0.18f, 0.80f, 0.52f));
        DrawRect(new Rect2(-2.2f, -9f, 4.4f, 6f), new Color(0.84f, 0.96f, 0.92f));
        DrawRect(new Rect2(-3.2f, -1.5f, 2.5f, 6f), new Color(1f, 1f, 1f, 0.42f));
        if (isHouseDrink)
            DrawRect(new Rect2(-5f, 0.5f, 10f, 2.5f), new Color(1f, 0.84f, 0.26f));
        float flick = 0.85f + 0.25f * Mathf.Sin(elapsedTime * 38f);
        DrawCircle(new Vector2(0f, -11.5f), (isHouseDrink ? 4.8f : 3.8f) * flick, new Color(1f, 0.52f, 0.10f));
        DrawCircle(new Vector2(0f, -12f), (isHouseDrink ? 2.6f : 2.0f) * flick, new Color(1f, 0.94f, 0.46f));
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    void DrawOrganicCocktailPuddle(Vector2 center, float radiusPx, bool isHouseDrink, float elapsedTime)
    {
        const int segs = 32;
        var outer = new Vector2[segs];
        var inner = new Vector2[segs];
        var outline = new Vector2[segs + 1];
        for (int i = 0; i < segs; i++)
        {
            float a = i * (Mathf.Tau / segs);
            float wobble = 0.95f + 0.05f * Mathf.Sin(a * 3f + 0.6f) + 0.03f * Mathf.Cos(a * 5f - 1.1f);
            outer[i] = center + Vector2.FromAngle(a) * new Vector2(radiusPx * wobble, radiusPx * wobble * 0.72f);
            inner[i] = center + Vector2.FromAngle(a) * new Vector2(radiusPx * wobble * 0.66f, radiusPx * wobble * 0.46f) + new Vector2(-4f, -3f);
            outline[i] = outer[i];
        }
        outline[segs] = outer[0];
        DrawColoredPolygon(outer, isHouseDrink ? new Color(0.08f, 0.84f, 0.62f, 0.34f) : new Color(0.10f, 0.76f, 0.52f, 0.30f));
        DrawColoredPolygon(inner, isHouseDrink ? new Color(0.28f, 1.00f, 0.82f, 0.24f) : new Color(0.24f, 0.92f, 0.68f, 0.20f));
        DrawPolyline(outline, isHouseDrink ? WeaponEvolutionCatalog.DiamondBright : new Color(0.38f, 1f, 0.74f, 0.80f), isHouseDrink ? 2.4f : 1.8f, true);
        if (isHouseDrink)
            DrawPolyline(outline, new Color(1f, 0.86f, 0.28f, 0.45f), 1.2f, true);

        for (int k = 0; k < 6; k++)
        {
            float ang = k * 1.12f + elapsedTime * 0.7f;
            float br = (0.28f + (k % 3) * 0.22f) * radiusPx;
            Vector2 bp = center + new Vector2(Mathf.Cos(ang) * br, Mathf.Sin(ang) * br * 0.55f);
            float bSize = 2.4f + ((elapsedTime * 4.5f + k * 0.7f) % 3.8f);
            DrawCircle(bp, bSize, new Color(0.55f, 1.0f, 0.86f, 0.55f));
            DrawCircle(bp + new Vector2(-0.8f, -0.8f), bSize * 0.35f, new Color(1f, 1f, 1f, 0.65f));
        }
    }

    void DrawVipHandbag(Vector2 pos, float rot, bool evolved)
    {
        DrawSetTransform(pos, rot, Vector2.One);
        DrawRect(new Rect2(-12f, -9f, 24f, 18f), new Color(0.05f, 0.02f, 0.08f, 0.95f));
        DrawRect(new Rect2(-10.5f, -7.5f, 21f, 15f), evolved ? new Color(0.88f, 0.16f, 0.46f) : new Color(0.72f, 0.18f, 0.52f));
        DrawRect(new Rect2(-10.5f, -7.5f, 21f, 5.5f), evolved ? new Color(1f, 0.30f, 0.58f) : new Color(0.84f, 0.28f, 0.64f));
        DrawRect(new Rect2(-10.5f, -7.5f, 21f, 15f), CasinoUiTheme.GoldBright, false, 1.8f);
        DrawArc(new Vector2(0f, -7.5f), 5.5f, Mathf.Pi, Mathf.Tau, 12, CasinoUiTheme.GoldBright, 2.2f, true);
        DrawDiamondMark(new Vector2(0f, -1.5f), 3.2f, 3.6f, CasinoUiTheme.GoldBright);
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    // ---------- Palco animado ao vivo 60 FPS para TODAS as 13 Evoluções (#116) ----------

    void DrawEvolutionRecipeBadge()
    {
        var pill = new Rect2(10f, 7f, 122f, 34f);
        DrawRect(pill, new Color(0.03f, 0.09f, 0.20f, 0.94f));
        DrawRect(pill, WeaponEvolutionCatalog.DiamondColor, filled: false, width: 1.8f);
        DrawLine(new Vector2(14f, 9f), new Vector2(128f, 9f), new Color(WeaponEvolutionCatalog.DiamondBright, 0.45f), 1.2f);

        if (evoBaseWeaponIcon != null)
            DrawTextureRect(evoBaseWeaponIcon, new Rect2(16f, 12f, 24f, 24f), false, Colors.White);

        DrawString(CasinoUiTheme.HeavyFont, new Vector2(44f, 30f), "+",
            HorizontalAlignment.Center, 14f, 16, WeaponEvolutionCatalog.DiamondBright);

        if (evoPassiveIcon != null)
            DrawTextureRect(evoPassiveIcon, new Rect2(60f, 12f, 24f, 24f), false, Colors.White);

        DrawString(CasinoUiTheme.HeavyFont, new Vector2(89f, 30f), "→ ◆",
            HorizontalAlignment.Left, 38f, 14, WeaponEvolutionCatalog.DiamondBright);
    }

    void DrawMiniFichaTarget(Vector2 pos, float hpFrac, bool flash = false, Color? tintOverride = null)
    {
        var fTex = FrameAt(fichaFrames, 8f);
        if (fTex != null)
        {
            Color tint = flash ? new Color(2.0f, 0.85f, 0.85f, 1f) : (tintOverride ?? Colors.White);
            DrawTextureRect(fTex, new Rect2(pos - new Vector2(22f, 22f), new Vector2(44f, 44f)), false, tint);
        }
        if (hpFrac < 0.99f && hpFrac > 0f)
            DrawMiniHpBar(new Vector2(pos.X, pos.Y - 28f), 38f, hpFrac, hpFrac <= 0.30f ? CasinoUiTheme.Crimson : CasinoUiTheme.Emerald, Colors.White);
    }

    void DrawEvoShooter(Vector2 playerPos, float recoilPx = 0f, bool auraSpeed = false)
    {
        if (auraSpeed)
        {
            float p = 0.5f + 0.5f * Mathf.Sin(time * 9f);
            DrawArc(playerPos + new Vector2(0f, 14f), 26f + p * 5f, 0f, Mathf.Tau, 24,
                new Color(0.32f, 1.0f, 0.72f, 0.65f), 2.5f, true);
        }
        DrawMiniPlayer(playerPos, 1.85f);

        bool isBallistic = evoBaseWeapon == null || evoBaseWeapon.Behavior == WeaponData.WeaponBehavior.Ballistic;
        Texture2D gunTex = evoCustomWeaponSprite ?? (isBallistic ? (evoBaseWeapon?.WeaponSprite ?? staticIcon) : null);
        Vector2 handPos = playerPos + new Vector2(32f - recoilPx, 2f);
        if (gunTex != null)
        {
            Vector2 gSize = FitBox(gunTex.GetSize(), new Vector2(48f, 30f));
            DrawCircle(handPos, 15f, new Color(WeaponEvolutionCatalog.DiamondColor, 0.16f));
            DrawTextureRect(gunTex, new Rect2(handPos - gSize * 0.5f, gSize), false,
                WeaponEvolutionCatalog.EvaluateOrbitDiamondModulate(time));
        }
        else if (previewEvolution == WeaponEvolutionId.BastaoDeChoque)
        {
            // Bastão de Choque estilizado na mão do Dicehead enquanto o sprite final (#120) não chega
            DrawSetTransform(handPos + new Vector2(-4f, 0f), -0.45f + recoilPx * 0.08f, Vector2.One);
            DrawRect(new Rect2(-4f, -15f, 8f, 30f), new Color(0.14f, 0.10f, 0.22f));
            DrawRect(new Rect2(-4f, -15f, 8f, 10f), WeaponEvolutionCatalog.DiamondBright);
            DrawRect(new Rect2(-4f, -15f, 8f, 30f), CasinoUiTheme.GoldBright, false, 1.6f);
            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        }
        else
        {
            // Aura discreta azul-diamante na mão pronta para arremesso/plantio das novas armas (sem pistola placeholder!)
            DrawCircle(handPos - new Vector2(6f, 0f), 11f, new Color(WeaponEvolutionCatalog.DiamondColor, 0.22f));
        }
    }

    void DrawEvolutionDemo(Vector2 size, Vector2 center)
    {
        DrawEvolutionRecipeBadge();

        Vector2 playerPos = new Vector2(size.X * 0.14f, center.Y + 8f);
        Vector2 muzzle = playerPos + new Vector2(56f, 0f);
        Vector2 t0 = new Vector2(size.X * 0.56f, center.Y + 8f + Mathf.Sin(time * 2.8f) * 5f);
        Vector2 t1 = new Vector2(size.X * 0.72f, center.Y - 30f + Mathf.Sin(time * 2.8f + 1.8f) * 5f);
        Vector2 t2 = new Vector2(size.X * 0.84f, center.Y + 34f + Mathf.Sin(time * 2.8f + 3.4f) * 5f);

        switch (previewEvolution)
        {
            case WeaponEvolutionId.PistolasGemeas:
            {
                float c = time % 0.55f;
                float prog = Mathf.Clamp(c / 0.42f, 0f, 1f);
                DrawEvoShooter(playerPos, c < 0.08f ? 4f : 0f);
                bool hit = prog > 0.86f;
                DrawMiniFichaTarget(t0, 1f - ((time * 0.45f) % 0.85f), hit);
                DrawMiniFichaTarget(t1, 0.85f);
                DrawMiniFichaTarget(t2, 0.70f);
                if (c < 0.42f)
                {
                    Vector2 p = muzzle.Lerp(t0, prog);
                    foreach (float dy in new[] { -7f, 7f })
                    {
                        Vector2 bp = p + new Vector2(0f, dy);
                        DrawLine(bp - new Vector2(18f, 0f), bp, new Color(WeaponEvolutionCatalog.DiamondColor, 0.75f), 3.5f, true);
                        DrawCircle(bp, 4.2f, WeaponEvolutionCatalog.DiamondBright);
                        DrawCircle(bp, 2.0f, Colors.White);
                    }
                }
                break;
            }

            case WeaponEvolutionId.TamborDaFortuna:
            {
                float c = time % 1.45f;
                DrawEvoShooter(playerPos, c < 0.12f ? 6f : 0f);
                bool hit1 = c >= 0.42f && c < 0.58f;
                bool hit2 = c >= 0.84f && c < 1.02f;
                DrawMiniFichaTarget(t0, hit1 ? 0.45f : 0.72f, hit1);
                DrawMiniFichaTarget(t1, hit2 ? 0.52f : 0.88f, hit2);
                DrawMiniFichaTarget(t2, 1.0f);

                if (c < 0.44f)
                {
                    Vector2 p = muzzle.Lerp(t0, c / 0.44f);
                    DrawLine(p - new Vector2(24f, 0f), p, CasinoUiTheme.GoldBright, 4.5f, true);
                    DrawCircle(p, 5.5f, Colors.White);
                }
                else if (c < 0.88f)
                {
                    float rt = (c - 0.44f) / 0.44f;
                    Vector2 rp = t0.Lerp(t1, rt);
                    DrawLine(t0, rp, new Color(1f, 0.86f, 0.24f, 0.85f), 3.2f, true);
                    DrawCircle(rp, 5.0f, CasinoUiTheme.GoldBright);
                    DrawArc(t0, 10f + rt * 28f, 0f, Mathf.Tau, 20, new Color(1f, 0.86f, 0.24f, 1f - rt), 2.5f, true);
                    DrawString(CasinoUiTheme.HeavyFont, t0 + new Vector2(-22f, -30f - rt * 10f), "CRIT!",
                        HorizontalAlignment.Center, 44f, 13, CasinoUiTheme.GoldBright);
                }
                else if (c < 1.15f)
                {
                    float pt = (c - 0.88f) / 0.27f;
                    DrawArc(t1, 10f + pt * 26f, 0f, Mathf.Tau, 20, new Color(1f, 0.86f, 0.24f, 1f - pt), 3f, true);
                }
                break;
            }

            case WeaponEvolutionId.CanoDuplo:
            {
                float c = time % 1.35f;
                DrawEvoShooter(playerPos, c < 0.14f ? 7f : 0f);
                bool hit = c > 0.24f && c < 0.42f;
                DrawMiniFichaTarget(t0, hit ? 0.40f : 0.70f, hit);
                DrawMiniFichaTarget(t1, hit ? 0.55f : 0.82f, hit);
                DrawMiniFichaTarget(t2, hit ? 0.55f : 0.82f, hit);

                if (c < 0.48f)
                {
                    float t = c / 0.48f;
                    float waveR = Mathf.Lerp(18f, 195f, t);
                    DrawArc(muzzle, waveR, -0.46f, 0.46f, 20, new Color(WeaponEvolutionCatalog.DiamondBright, 1f - t), 7f * (1f - t * 0.5f), true);
                    DrawArc(muzzle, waveR * 0.85f, -0.42f, 0.42f, 18, new Color(1f, 0.86f, 0.26f, 0.85f * (1f - t)), 3.5f, true);
                    for (int k = 0; k < 6; k++)
                    {
                        float ang = Mathf.Lerp(-0.34f, 0.34f, k / 5f);
                        Vector2 bp = muzzle + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (t * 250f);
                        DrawCircle(bp, 3.2f, CasinoUiTheme.GoldBright);
                    }
                }
                break;
            }

            case WeaponEvolutionId.RajadaDeFogo:
            {
                float c = time % 1.80f;
                int hitIdx = Mathf.Clamp((int)(c / 0.32f), 0, 4);
                float sub = (c % 0.32f) / 0.32f;
                DrawEvoShooter(playerPos, sub < 0.2f && hitIdx < 4 ? 3.5f : 0f);
                bool detonate = c >= 1.28f;
                float detT = detonate ? Mathf.Clamp((c - 1.28f) / 0.52f, 0f, 1f) : 0f;

                DrawMiniFichaTarget(t0, detonate ? 0.18f : 1f - hitIdx * 0.15f, detonate && detT < 0.25f, new Color(1.1f, 0.80f, 0.55f));
                DrawMiniFichaTarget(t1, detonate ? 0.55f : 0.90f, detonate && detT < 0.25f);
                DrawMiniFichaTarget(t2, detonate ? 0.55f : 0.90f, detonate && detT < 0.25f);

                // Chama contínua no alvo em combustão
                float flame = 0.5f + 0.5f * Mathf.Sin(time * 18f);
                DrawCircle(t0 + new Vector2(0f, -14f), 9f + flame * 4f, new Color(1f, 0.45f, 0.10f, 0.55f));
                if (!detonate)
                {
                    Vector2 bp = muzzle.Lerp(t0, sub);
                    DrawCircle(bp, 4f, new Color(1f, 0.55f, 0.15f));
                    DrawString(CasinoUiTheme.HeavyFont, t0 + new Vector2(-18f, -34f), $"{Mathf.Min(hitIdx + 1, 4)}/4",
                        HorizontalAlignment.Center, 36f, 12, new Color(1f, 0.65f, 0.22f));
                }
                else
                {
                    float r = Mathf.Lerp(16f, 78f, detT);
                    DrawCircle(t0, r * 0.72f, new Color(1f, 0.38f, 0.08f, 0.32f * (1f - detT)));
                    DrawArc(t0, r, 0f, Mathf.Tau, 28, new Color(1f, 0.76f, 0.22f, 1f - detT), 5f * (1f - detT), true);
                }
                break;
            }

            case WeaponEvolutionId.TiroPesado:
            {
                float c = time % 1.15f;
                float prog = Mathf.Clamp(c / 0.75f, 0f, 1f);
                DrawEvoShooter(playerPos, c < 0.14f ? 7f : 0f);
                float push0 = c > 0.32f && c < 0.95f ? Mathf.Sin(Mathf.Clamp((c - 0.32f) / 0.63f, 0f, 1f) * Mathf.Pi) * 24f : 0f;
                float push1 = c > 0.54f && c < 1.10f ? Mathf.Sin(Mathf.Clamp((c - 0.54f) / 0.56f, 0f, 1f) * Mathf.Pi) * 24f : 0f;

                Vector2 p0 = new Vector2(size.X * 0.54f + push0, center.Y + 8f);
                Vector2 p1 = new Vector2(size.X * 0.74f + push1, center.Y + 8f);
                DrawMiniFichaTarget(p0, 0.55f, c > 0.30f && c < 0.44f);
                DrawMiniFichaTarget(p1, 0.62f, c > 0.52f && c < 0.66f);

                if (c < 0.78f)
                {
                    Vector2 bp = muzzle.Lerp(new Vector2(size.X * 0.92f, center.Y + 8f), prog);
                    DrawLine(bp - new Vector2(30f, 0f), bp, new Color(WeaponEvolutionCatalog.DiamondColor, 0.75f), 7f, true);
                    DrawCircle(bp, 7.5f, WeaponEvolutionCatalog.DiamondBright);
                    DrawCircle(bp, 3.8f, Colors.White);
                }
                break;
            }

            case WeaponEvolutionId.Criometralhadora:
            {
                float c = time % 2.40f;
                bool frozen = c >= 1.35f && c < 2.25f;
                DrawEvoShooter(playerPos, !frozen && ((int)(time * 22f) % 2 == 0) ? 2.5f : 0f);
                Color cryoTint = frozen ? new Color(0.55f, 0.92f, 1.25f) : Colors.White;
                DrawMiniFichaTarget(t0, frozen ? 0.38f : 0.78f, !frozen && ((int)(time * 16f) % 3 == 0), cryoTint);
                DrawMiniFichaTarget(t1, 0.85f);

                if (!frozen)
                {
                    for (int k = 0; k < 4; k++)
                    {
                        float bt = ((time * 3.4f) + k * 0.25f) % 1f;
                        Vector2 bp = muzzle.Lerp(t0, bt) + new Vector2(0f, Mathf.Sin(k * 2.1f) * 3f);
                        DrawCircle(bp, 3.8f, WeaponEvolutionCatalog.DiamondBright);
                    }
                    int stacks = Mathf.Clamp((int)(c / 1.35f * 7f), 1, 7);
                    DrawString(CasinoUiTheme.HeavyFont, t0 + new Vector2(-18f, -34f), $"{stacks}/7",
                        HorizontalAlignment.Center, 36f, 12, WeaponEvolutionCatalog.DiamondBright);
                }
                else
                {
                    // Cristal de congelamento sobre a Ficha!
                    Vector2[] crystal =
                    {
                        t0 + new Vector2(0f, -30f),
                        t0 + new Vector2(24f, -8f),
                        t0 + new Vector2(18f, 24f),
                        t0 + new Vector2(-18f, 24f),
                        t0 + new Vector2(-24f, -8f),
                    };
                    DrawColoredPolygon(crystal, new Color(0.42f, 0.88f, 1.0f, 0.38f));
                    DrawPolyline(new[] { crystal[0], crystal[1], crystal[2], crystal[3], crystal[4], crystal[0] },
                        new Color(0.82f, 0.97f, 1.0f, 0.95f), 2.2f, true);
                    DrawString(CasinoUiTheme.HeavyFont, t0 + new Vector2(-36f, -36f), "CONGELADO",
                        HorizontalAlignment.Center, 72f, 11, WeaponEvolutionCatalog.DiamondBright);
                }
                break;
            }

            case WeaponEvolutionId.BalaMarcada:
            {
                float c = time % 1.65f;
                DrawEvoShooter(playerPos, c < 0.12f ? 5f : 0f);
                bool marked = c >= 0.34f;
                DrawMiniFichaTarget(t0, marked ? 0.42f : 0.85f, c > 0.30f && c < 0.45f);
                DrawMiniFichaTarget(t1, 0.78f);

                if (c < 0.55f)
                {
                    Vector2 bp = muzzle.Lerp(new Vector2(size.X * 0.88f, center.Y + 8f), c / 0.55f);
                    DrawLine(bp - new Vector2(24f, 0f), bp, CasinoUiTheme.Crimson, 3.8f, true);
                    DrawCircle(bp, 4.5f, CasinoUiTheme.GoldBright);
                }
                if (marked)
                {
                    float ang = time * 3.5f;
                    Vector2 mc = t0 + new Vector2(0f, -34f);
                    DrawArc(mc, 11f, ang, ang + Mathf.Pi * 1.4f, 18, CasinoUiTheme.Crimson, 2.5f, true);
                    DrawCircle(mc, 4f, CasinoUiTheme.GoldBright);
                    DrawString(CasinoUiTheme.HeavyFont, mc + new Vector2(14f, 5f), "+20%",
                        HorizontalAlignment.Left, 44f, 12, CasinoUiTheme.GoldBright);
                }
                break;
            }

            case WeaponEvolutionId.MiraLaser:
            {
                float c = time % 1.60f;
                Vector2 p0 = new Vector2(size.X * 0.50f, center.Y + 8f);
                Vector2 p1 = new Vector2(size.X * 0.67f, center.Y + 8f);
                Vector2 p2 = new Vector2(size.X * 0.84f, center.Y + 8f);
                Vector2 beamEnd = new Vector2(size.X - 18f, center.Y + 8f);
                bool firing = c >= 0.68f && c < 1.18f;
                DrawEvoShooter(playerPos, firing ? 6f : 0f);
                DrawMiniFichaTarget(p0, firing ? 0.22f : 0.75f, firing);
                DrawMiniFichaTarget(p1, firing ? 0.36f : 0.80f, firing);
                DrawMiniFichaTarget(p2, firing ? 0.50f : 0.86f, firing);

                if (!firing)
                {
                    DrawLine(muzzle, beamEnd, new Color(1f, 0.24f, 0.38f, 0.35f), 1.4f, true);
                    DrawLine(muzzle, beamEnd, new Color(1f, 0.86f, 0.32f, 0.25f), 3.0f, true);
                }
                else
                {
                    float fade = 1f - (c - 0.68f) / 0.50f;
                    // Estética de Cassino do EvolutionFx.LaserBeamNode: halo carmesim + feixe ouro + núcleo branco + losangos ♦ + estrelas!
                    DrawLine(muzzle, beamEnd, new Color(1f, 0.22f, 0.36f, 0.42f * fade), 18f * fade, true);
                    DrawLine(muzzle, beamEnd, new Color(1f, 0.84f, 0.26f, 0.92f * fade), 8.5f * fade, true);
                    DrawLine(muzzle, beamEnd, new Color(1f, 0.99f, 0.92f, fade), 3.2f, true);
                    for (int d = 1; d <= 5; d++)
                    {
                        Vector2 dp = muzzle.Lerp(beamEnd, d / 6f);
                        bool gold = (d & 1) == 0;
                        DrawDiamondMark(dp, 7.2f * fade, 4.6f * fade,
                            gold ? new Color(1f, 0.90f, 0.36f, fade) : new Color(1f, 0.24f, 0.38f, fade));
                        DrawDiamondMark(dp, 3.0f * fade, 2.0f * fade, new Color(1f, 1f, 1f, fade));
                    }
                    DrawFourPointStar(muzzle, 11f * fade, new Color(1f, 0.86f, 0.28f, fade), new Color(1f, 1f, 1f, fade));
                    foreach (var hitP in new[] { p0, p1, p2 })
                        DrawFourPointStar(hitP, 13f * fade, new Color(WeaponEvolutionCatalog.DiamondBright, fade), new Color(1f, 1f, 1f, fade));
                }
                break;
            }

            case WeaponEvolutionId.Granada:
            {
                float c = time % 2.35f;
                Vector2 impact = new Vector2(size.X * 0.66f, center.Y + 8f);
                Vector2[] miniPos =
                {
                    impact + new Vector2(-46f, -36f),
                    impact + new Vector2(50f, -24f),
                    impact + new Vector2(6f, 42f),
                };
                DrawEvoShooter(playerPos, c < 0.16f ? 5f : 0f);
                bool mainBoom = c >= 0.72f && c < 1.02f;
                bool subBoom = c >= 1.55f && c < 1.98f;
                DrawMiniFichaTarget(miniPos[0] + new Vector2(-10f, -4f), subBoom ? 0.28f : 0.75f, mainBoom || subBoom);
                DrawMiniFichaTarget(miniPos[1] + new Vector2(12f, 0f), subBoom ? 0.28f : 0.75f, mainBoom || subBoom);
                DrawMiniFichaTarget(miniPos[2] + new Vector2(10f, 6f), subBoom ? 0.28f : 0.75f, mainBoom || subBoom);

                if (c < 0.72f)
                {
                    float t = c / 0.72f;
                    Vector2 bp = muzzle.Lerp(impact, t) + new Vector2(0f, -Mathf.Sin(t * Mathf.Pi) * 28f);
                    DrawCasinoBomb(bp, 9.5f, isGranada: true, elapsedTime: time);
                }
                else if (c < 1.55f)
                {
                    float bt = Mathf.Clamp((c - 0.72f) / 0.35f, 0f, 1f);
                    if (bt < 1f)
                    {
                        DrawCircle(impact, 16f + bt * 42f, new Color(1f, 0.44f, 0.14f, 0.36f * (1f - bt)));
                        DrawArc(impact, 16f + bt * 52f, 0f, Mathf.Tau, 24, new Color(1f, 0.84f, 0.24f, 1f - bt), 4f, true);
                    }
                    float flyT = Mathf.Clamp((c - 0.72f) / 0.38f, 0f, 1f);
                    bool blink = ((int)(time * 18f) % 2) == 0;
                    for (int k = 0; k < 3; k++)
                    {
                        Vector2 mp = impact.Lerp(miniPos[k], flyT) + new Vector2(0f, -Mathf.Sin(flyT * Mathf.Pi) * 18f);
                        DrawCircle(mp, 6.2f, new Color(0.05f, 0.03f, 0.07f, 0.95f));
                        DrawCircle(mp, 5.0f, blink ? CasinoUiTheme.Crimson : new Color(0.24f, 0.10f, 0.16f));
                        DrawArc(mp, 5.0f, 0f, Mathf.Tau, 14, CasinoUiTheme.GoldBright, 1.6f, true);
                    }
                }
                else if (c < 2.10f)
                {
                    float st = (c - 1.55f) / 0.55f;
                    for (int k = 0; k < 3; k++)
                    {
                        DrawCircle(miniPos[k], 10f + st * 28f, new Color(1f, 0.38f, 0.16f, 0.34f * (1f - st)));
                        DrawArc(miniPos[k], 10f + st * 34f, 0f, Mathf.Tau, 20, new Color(1f, 0.86f, 0.26f, 1f - st), 3.5f * (1f - st), true);
                    }
                }
                break;
            }

            case WeaponEvolutionId.MinaMagnetica:
            {
                float c = time % 2.40f;
                Vector2 minePos = new Vector2(size.X * 0.64f, center.Y + 8f);
                DrawEvoShooter(playerPos);
                bool exploded = c >= 1.72f;
                float pull = Mathf.Clamp(c / 1.72f, 0f, 1f);

                Vector2 e0 = new Vector2(size.X * 0.48f, center.Y - 30f).Lerp(minePos + new Vector2(-14f, -8f), pull);
                Vector2 e1 = new Vector2(size.X * 0.84f, center.Y - 22f).Lerp(minePos + new Vector2(16f, -6f), pull);
                Vector2 e2 = new Vector2(size.X * 0.78f, center.Y + 48f).Lerp(minePos + new Vector2(10f, 14f), pull);

                if (!exploded)
                {
                    // Estética real de Mine.cs (#115): aro de roleta tracejado dourado-rubi + ondas contraindo + feixes com contas
                    const float pullR = 76f;
                    DrawCircle(minePos, pullR, new Color(0.45f, 0.10f, 0.32f, 0.08f));
                    const int dashes = 16;
                    float dashStep = Mathf.Tau / dashes;
                    for (int d = 0; d < dashes; d++)
                    {
                        float a0 = time * 0.55f + d * dashStep;
                        Color dashCol = (d & 1) == 0 ? new Color(1f, 0.82f, 0.28f, 0.52f) : new Color(0.95f, 0.26f, 0.46f, 0.44f);
                        DrawArc(minePos, pullR, a0, a0 + dashStep * 0.55f, 4, dashCol, 2.0f, true);
                    }
                    for (int k = 0; k < 2; k++)
                    {
                        float rt = 1f - ((time * 1.25f + k * 0.5f) % 1f);
                        DrawArc(minePos, 16f + rt * 60f, 0f, Mathf.Tau, 28,
                            new Color(1f, 0.84f, 0.34f, Mathf.Sin(rt * Mathf.Pi) * 0.55f), 1.8f, true);
                    }
                    foreach (var ep in new[] { e0, e1, e2 })
                    {
                        DrawLine(minePos, ep, new Color(0.98f, 0.30f, 0.48f, 0.42f), 3.4f, true);
                        DrawLine(minePos, ep, new Color(1f, 0.88f, 0.40f, 0.82f), 1.5f, true);
                        Vector2 bead = ep.Lerp(minePos, (time * 2.8f) % 1f);
                        DrawCircle(bead, 2.8f, new Color(1f, 0.96f, 0.72f, 0.92f));
                    }
                    DrawCasinoPokerChipMine(minePos, isMagnetic: true, armed: true, elapsedTime: time);
                }
                else
                {
                    float bt = Mathf.Clamp((c - 1.72f) / 0.68f, 0f, 1f);
                    DrawCircle(minePos, 18f + bt * 58f, new Color(0.98f, 0.32f, 0.46f, 0.30f * (1f - bt)));
                    DrawArc(minePos, 18f + bt * 68f, 0f, Mathf.Tau, 28, new Color(1f, 0.84f, 0.24f, 1f - bt), 5f * (1f - bt), true);
                }
                bool flash = exploded && c < 1.98f;
                DrawMiniFichaTarget(e0, exploded ? 0.22f : 0.88f, flash);
                DrawMiniFichaTarget(e1, exploded ? 0.22f : 0.88f, flash);
                DrawMiniFichaTarget(e2, exploded ? 0.22f : 0.88f, flash);
                break;
            }

            case WeaponEvolutionId.DrinkDaCasa:
            {
                float c = time % 2.60f;
                Vector2 puddleCenter = new Vector2(size.X * 0.58f, center.Y + 14f);
                bool hasPuddle = c >= 0.45f;
                DrawEvoShooter(playerPos, c < 0.14f ? 4f : 0f, auraSpeed: hasPuddle);

                if (hasPuddle)
                {
                    float pt = (c - 0.45f) / 2.15f;
                    DrawOrganicCocktailPuddle(puddleCenter, 72f, isHouseDrink: true, elapsedTime: time);
                    bool tickFlash = ((int)(pt * 10f) % 2) == 0 && ((pt * 10f) % 1f) < 0.22f;
                    DrawMiniFichaTarget(puddleCenter + new Vector2(-24f, -8f), 1f - pt * 0.65f, tickFlash, new Color(0.75f, 1.0f, 0.90f));
                    DrawMiniFichaTarget(puddleCenter + new Vector2(30f, 6f), 1f - pt * 0.55f, tickFlash, new Color(0.75f, 1.0f, 0.90f));
                }
                else
                {
                    float ft = c / 0.45f;
                    Vector2 bp = muzzle.Lerp(puddleCenter, ft) + new Vector2(0f, -Mathf.Sin(ft * Mathf.Pi) * 26f);
                    DrawCocktailBottle(bp, isHouseDrink: true, elapsedTime: time);
                    DrawMiniFichaTarget(puddleCenter + new Vector2(-24f, -8f), 1.0f);
                    DrawMiniFichaTarget(puddleCenter + new Vector2(30f, 6f), 1.0f);
                }
                break;
            }

            case WeaponEvolutionId.BolsaGiratoria:
            {
                float c = time % 2.15f;
                Vector2 spinSpot = new Vector2(size.X * 0.68f, center.Y + 8f);
                DrawEvoShooter(playerPos, c < 0.12f ? 5f : 0f);
                bool spinning = c >= 0.55f && c < 1.50f;
                bool tickHit = spinning && (((c - 0.55f) % 0.28f) < 0.09f);

                DrawMiniFichaTarget(spinSpot + new Vector2(-34f, -24f), spinning ? 0.45f : 0.85f, tickHit);
                DrawMiniFichaTarget(spinSpot + new Vector2(38f, 20f), spinning ? 0.45f : 0.85f, tickHit);

                Vector2 bagPos;
                if (c < 0.55f) bagPos = muzzle.Lerp(spinSpot, c / 0.55f);
                else if (c < 1.50f) bagPos = spinSpot;
                else bagPos = spinSpot.Lerp(playerPos + new Vector2(20f, 0f), (c - 1.50f) / 0.65f);

                if (spinning)
                {
                    float rot = time * 14f;
                    DrawCircle(spinSpot, 50f, new Color(1f, 0.78f, 0.22f, 0.12f));
                    DrawCrescentArc(spinSpot, 48f, rot, 1.35f, 8.5f, new Color(1f, 0.84f, 0.26f, 0.86f));
                    DrawCrescentArc(spinSpot, 48f, rot + Mathf.Pi, 1.35f, 8.5f, new Color(1f, 0.28f, 0.56f, 0.78f));
                    DrawArc(spinSpot, 33f, -rot * 1.2f, -rot * 1.2f + Mathf.Pi * 1.15f, 22, new Color(1f, 0.96f, 0.78f, 0.70f), 2.2f, true);
                }
                DrawVipHandbag(bagPos, time * (spinning ? 18f : 10f), evolved: true);
                break;
            }

            case WeaponEvolutionId.BastaoDeChoque:
            {
                float c = time % 1.25f;
                Vector2 closePos = new Vector2(size.X * 0.34f, center.Y + 8f);
                Vector2 midPos = new Vector2(size.X * 0.60f, center.Y + 8f);
                Vector2 farPos = new Vector2(size.X * 0.80f, center.Y + 8f);
                DrawEvoShooter(playerPos, c < 0.12f ? -5f : 0f);

                bool meleeHit = c < 0.22f;
                bool waveHitMid = c >= 0.25f && c < 0.44f;
                bool waveHitFar = c >= 0.44f && c < 0.66f;
                DrawMiniFichaTarget(closePos, meleeHit ? 0.40f : 0.72f, meleeHit);
                DrawMiniFichaTarget(midPos, waveHitMid ? 0.52f : 0.82f, waveHitMid);
                DrawMiniFichaTarget(farPos, waveHitFar ? 0.58f : 0.88f, waveHitFar);

                // Arco corpo a corpo dourado-branco
                if (c < 0.28f)
                {
                    float mt = c / 0.28f;
                    DrawCrescentArc(playerPos + new Vector2(18f, 0f), 64f, 0f, 0.95f, 14f * (1f - mt * 0.4f),
                        new Color(1f, 0.84f, 0.26f, 1f - mt));
                    DrawCrescentArc(playerPos + new Vector2(18f, 0f), 62f, 0f, 0.84f, 6f * (1f - mt * 0.4f),
                        new Color(1f, 0.98f, 0.90f, 1f - mt));
                }
                // Onda de choque VIP Cassino (mesma estética de EvolutionFx.ShockBatonWaveNode: violeta-magenta + ouro + branco!)
                if (c < 0.82f)
                {
                    float wt = c / 0.82f;
                    float ease = 1f - (1f - wt) * (1f - wt);
                    float alpha = wt < 0.60f ? 1f : 1f - (wt - 0.60f) / 0.40f;
                    Vector2 waveStart = playerPos + new Vector2(44f, 0f);
                    Vector2 waveEnd = new Vector2(size.X * 0.88f, center.Y + 8f);
                    Vector2 head = waveStart.Lerp(waveEnd, ease);
                    Vector2 tail = waveStart.Lerp(waveEnd, Mathf.Max(0f, ease - 0.65f));

                    var neonViolet = new Color(0.84f, 0.22f, 1.00f);
                    var goldMid = new Color(1f, 0.86f, 0.26f);
                    var hotCore = new Color(1f, 0.99f, 0.92f);

                    foreach (float sy in new[] { -22f, 22f })
                    {
                        DrawLine(tail + new Vector2(0f, sy), head + new Vector2(0f, sy), new Color(neonViolet, alpha * 0.72f), 2.8f, true);
                        DrawLine(tail + new Vector2(0f, sy), head + new Vector2(0f, sy), new Color(hotCore, alpha * 0.85f), 1.2f, true);
                    }
                    Vector2 arcC = head - new Vector2(20f, 0f);
                    DrawCrescentArc(arcC, 30f, 0f, 0.90f, 16f, new Color(neonViolet, alpha * 0.62f));
                    DrawCrescentArc(arcC, 28f, 0f, 0.88f, 10f, new Color(goldMid, alpha * 0.95f));
                    DrawCrescentArc(arcC, 27f, 0f, 0.80f, 4.8f, new Color(hotCore, alpha));
                    if (ease > 0.65f)
                        DrawFourPointStar(waveEnd, 14f * alpha, new Color(goldMid, alpha), new Color(hotCore, alpha));
                }
                break;
            }
        }
    }

    static Vector2 FitBox(Vector2 src, Vector2 box)
    {
        if (src.X <= 0f || src.Y <= 0f) return box;
        float s = Mathf.Min(box.X / src.X, box.Y / src.Y);
        return src * s;
    }
}
