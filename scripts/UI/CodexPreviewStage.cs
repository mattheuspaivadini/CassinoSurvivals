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
            if (entry.PreviewBossKind.HasValue)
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
            if (previewWeapon != null) TickWeaponPreview(dt);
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

        if (previewEnemy != null)
            DrawEnemyEffects(size, center);
        else if (previewWeapon != null)
            DrawWeaponDemo(size, center);
        else
            DrawIconShowcase(size, center);
    }

    void DrawStageBackdrop(Vector2 size, Vector2 center)
    {
        Color baseBg = currentState == CodexUnlockState.Unlocked
            ? new Color(0.16f, 0.04f, 0.12f, 0.96f)
            : new Color(0.10f, 0.04f, 0.19f, 0.96f);
        DrawRect(new Rect2(Vector2.Zero, size), baseBg);

        Color gridCol = currentState == CodexUnlockState.Unlocked
            ? new Color(0.32f, 0.08f, 0.20f, 0.38f)
            : new Color(0.28f, 0.16f, 0.44f, 0.30f);
        const float step = 28f;
        for (float x = -size.Y; x < size.X + size.Y; x += step)
        {
            DrawLine(new Vector2(x, 0f), new Vector2(x + size.Y * 0.5f, size.Y), gridCol, 1.2f);
            DrawLine(new Vector2(x, size.Y), new Vector2(x + size.Y * 0.5f, 0f), gridCol, 1.2f);
        }

        if (currentState == CodexUnlockState.Unlocked)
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

    static Vector2 FitBox(Vector2 src, Vector2 box)
    {
        if (src.X <= 0f || src.Y <= 0f) return box;
        float s = Mathf.Min(box.X / src.X, box.Y / src.Y);
        return src * s;
    }
}
