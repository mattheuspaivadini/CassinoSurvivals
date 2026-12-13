using System;
using Godot;

/// <summary>
/// Conteúdo reutilizável da tela "COMO JOGAR / CONTROLES" (issue #60),
/// com keycaps táteis, ícones reais das estações/moedas e alto contraste.
/// </summary>
public static class ControlsGuideUI
{
    const string ResetTutorialButtonName = "ResetTutorialButton";

    public static VBoxContainer Build(
        Action onBack,
        string backLabel = "VOLTAR  (ESC)",
        bool showResetTutorial = true,
        Action onPlayTutorial = null)
    {
        var root = new VBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        root.AddThemeConstantOverride("separation", 14);

        root.AddChild(CasinoUiTheme.MakeTitle("MANUAL DO CASSINO", 46, CasinoUiTheme.Gold));

        var columns = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        columns.AddThemeConstantOverride("separation", 20);
        root.AddChild(columns);

        // Coluna esquerda: Controles com keycaps 3D táteis
        var leftCard = new PanelContainer
        {
            CustomMinimumSize = new Vector2(465f, 0f),
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        CasinoUiTheme.StyleCard(leftCard, CasinoUiTheme.Cyan, CasinoUiTheme.CardBg, padH: 18, padV: 14);
        columns.AddChild(leftCard);

        var leftCol = new VBoxContainer();
        leftCol.AddThemeConstantOverride("separation", 9);
        leftCard.AddChild(leftCol);
        leftCol.AddChild(CasinoUiTheme.MakeSectionHeader("CONTROLES DE COMBATE", CasinoUiTheme.Cyan, 19));

        AddKeyRow(leftCol, "WASD / Setas", "Mover pela arena");
        AddKeyRow(leftCol, "ESPAÇO", "Dash (atravessa inimigos sem travar)");
        AddKeyRow(leftCol, "Z / X / C", "Usar bebida guardada (Cura / Dano / Vel.)");
        AddKeyRow(leftCol, "T", "Alternar Mira Automática / Mouse");
        AddKeyRow(leftCol, "R", "Recarregar arma manualmente");
        AddKeyRow(leftCol, "1 / 2 · Scroll", "Trocar entre os 2 Slots de Arma");
        AddKeyRow(leftCol, "E", "Usar estações na Sala de Descanso");
        AddKeyRow(leftCol, "TAB", "Segurar para ver Resumo da Build");
        AddKeyRow(leftCol, "ESC", "Pausa / fechar telas");

        // Coluna direita: Moedas e Estações com ícones reais do jogo
        var rightCard = new PanelContainer
        {
            CustomMinimumSize = new Vector2(535f, 0f),
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
        };
        CasinoUiTheme.StyleCard(rightCard, CasinoUiTheme.Gold, CasinoUiTheme.CardBg, padH: 18, padV: 14);
        columns.AddChild(rightCard);

        var rightCol = new VBoxContainer();
        rightCol.AddThemeConstantOverride("separation", 9);
        rightCard.AddChild(rightCol);
        rightCol.AddChild(CasinoUiTheme.MakeSectionHeader("MOEDAS & PROGRESSÃO", CasinoUiTheme.Gold, 19));

        AddIconInfoRow(rightCol, "res://assets/sprites/ficha_dourada.png", "Fichas (Run)",
            "Caem de Dourados e Bosses. Gastas na Sala de Descanso; sobras viram Cash Out ($10 cada).",
            CasinoUiTheme.GoldBright);
        AddIconInfoRow(rightCol, "res://assets/molduras/loja_externa/vigor_3.png", "Dinheiro $ (Permanente)",
            "Salvo entre partidas para comprar upgrades definitivos na Loja Externa.",
            CasinoUiTheme.Emerald);

        rightCol.AddChild(new Control { CustomMinimumSize = new Vector2(0f, 2f) });
        rightCol.AddChild(CasinoUiTheme.MakeSectionHeader("SALA DE DESCANSO (4 ESTAÇÕES)", CasinoUiTheme.Magenta, 19));

        AddIconInfoRow(rightCol, "res://assets/molduras/bar/cura.png", "Balcão do Bar · 1 Ficha",
            "Guarde até 1 de cada bebida e ative no combate com [Z], [X] ou [C].",
            CasinoUiTheme.Magenta);
        AddIconInfoRow(rightCol, "res://assets/molduras/o_que/dano.png", "Melhorias · 1 Ficha",
            "Bônus permanente na run (5% a 30%) para Jogador ou Arma.",
            CasinoUiTheme.Cyan);
        AddIconInfoRow(rightCol, "res://assets/molduras/armas/pistola.png", "Armas · 2 Fichas",
            "Sorteia 3 rolos entre as 8 armas (1x=+1, 2x=+2, 3x=+3 níveis).",
            CasinoUiTheme.Gold);
        AddIconInfoRow(rightCol, "res://assets/molduras/roleta/777.png", "Mesa de Roleta · 4–5 Fichas",
            "Escolhe 1 de 2 Passivas Únicas (máx. 1 por sala).",
            CasinoUiTheme.PurpleAccent);

        // Rodapé com botões chanfrados
        var footerRow = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center };
        footerRow.AddThemeConstantOverride("separation", 18);
        root.AddChild(footerRow);

        if (onPlayTutorial != null)
        {
            var tutBtn = new Button
            {
                Text = "JOGAR TUTORIAL (FASE 0)",
                CustomMinimumSize = new Vector2(320f, 52f),
            };
            CasinoUiTheme.StyleButton(tutBtn, UiTone.Emerald, fontSize: 20, minHeight: 52f);
            tutBtn.Pressed += () => onPlayTutorial.Invoke();
            footerRow.AddChild(tutBtn);
        }
        else if (showResetTutorial)
        {
            var resetBtn = new Button
            {
                Name = ResetTutorialButtonName,
                Text = "REVER TUTORIAL NA PRÓXIMA RUN",
                CustomMinimumSize = new Vector2(360f, 52f),
            };
            CasinoUiTheme.StyleButton(resetBtn, UiTone.Purple, fontSize: 18, minHeight: 52f);
            RefreshTutorialResetButton(resetBtn, justReactivated: false);
            resetBtn.Pressed += () =>
            {
                OnboardingGuide.ResetForNextRun();
                RefreshTutorialResetButton(resetBtn, justReactivated: true);
            };
            footerRow.AddChild(resetBtn);
        }

        var backBtn = new Button
        {
            Text = backLabel,
            CustomMinimumSize = new Vector2(270f, 52f),
        };
        CasinoUiTheme.StyleButton(backBtn, UiTone.Gold, fontSize: 22, minHeight: 52f);
        backBtn.Pressed += () => onBack?.Invoke();
        footerRow.AddChild(backBtn);

        return root;
    }

    /// <summary>Atualiza o botão de reativar tutorial conforme OnboardingGuide.Completed.</summary>
    public static void RefreshTutorialResetButton(Control guideContainer)
    {
        if (guideContainer == null || !GodotObject.IsInstanceValid(guideContainer)) return;
        var resetBtn = guideContainer as Button
            ?? guideContainer.FindChild(ResetTutorialButtonName, recursive: true, owned: false) as Button;
        RefreshTutorialResetButton(resetBtn, justReactivated: false);
    }

    static void RefreshTutorialResetButton(Button resetBtn, bool justReactivated)
    {
        if (resetBtn == null || !GodotObject.IsInstanceValid(resetBtn)) return;
        bool canReset = OnboardingGuide.Completed;
        resetBtn.Disabled = !canReset;
        resetBtn.Text = canReset
            ? "REVER TUTORIAL NA PRÓXIMA RUN"
            : justReactivated ? "TUTORIAL REATIVADO!" : "TUTORIAL ATIVO NA PRÓXIMA RUN";
    }

    static void AddKeyRow(Container parent, string key, string desc)
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin };
        row.AddThemeConstantOverride("separation", 12);
        parent.AddChild(row);

        var cap = CasinoUiTheme.MakeKeycap(key, CasinoUiTheme.Cyan);
        cap.CustomMinimumSize = new Vector2(138f, 30f);
        row.AddChild(cap);

        var lbl = new Label
        {
            Text = desc,
            VerticalAlignment = VerticalAlignment.Center,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
        };
        lbl.AddThemeFontSizeOverride("font_size", 16);
        lbl.AddThemeFontOverride("font", CasinoUiTheme.BoldFont);
        lbl.AddThemeColorOverride("font_color", CasinoUiTheme.TextPrimary);
        CasinoUiTheme.ApplyOutline(lbl, 3, shadow: false);
        row.AddChild(lbl);
    }

    static void AddIconInfoRow(Container parent, string iconPath, string title, string desc, Color titleColor)
    {
        var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin };
        row.AddThemeConstantOverride("separation", 10);
        parent.AddChild(row);

        var iconFrame = new PanelContainer
        {
            CustomMinimumSize = new Vector2(44f, 44f),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
        };
        CasinoUiTheme.StyleCard(iconFrame, new Color(titleColor.R, titleColor.G, titleColor.B, 0.72f),
            CasinoUiTheme.CardBgDark, padH: 4, padV: 4, radius: 8);
        row.AddChild(iconFrame);

        var tex = CasinoUiTheme.LoadTexture(iconPath);
        iconFrame.AddChild(new TextureRect
        {
            Texture = tex,
            CustomMinimumSize = new Vector2(34f, 34f),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        });

        var textCol = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        textCol.AddThemeConstantOverride("separation", 1);
        row.AddChild(textCol);

        var tLbl = new Label { Text = title };
        tLbl.AddThemeFontSizeOverride("font_size", 16);
        tLbl.AddThemeFontOverride("font", CasinoUiTheme.HeavyFont);
        tLbl.AddThemeColorOverride("font_color", titleColor);
        CasinoUiTheme.ApplyOutline(tLbl, 3, shadow: false);
        textCol.AddChild(tLbl);

        var dLbl = new Label
        {
            Text = desc,
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        dLbl.AddThemeFontSizeOverride("font_size", 14);
        dLbl.AddThemeColorOverride("font_color", CasinoUiTheme.TextSecondary);
        textCol.AddChild(dLbl);
    }
}
