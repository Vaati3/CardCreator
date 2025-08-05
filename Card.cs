using Godot;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text.Json.Serialization;

public enum Environment
{
    Forest,
    Mountain,
    Plain,
    Desert
}

public enum CardCategory
{
    Creature,
    Trap,
    ContinuousTrap
}

public enum CostType {
    Normal,
    Sacrifice
}

public struct CardStats {
    [JsonInclude]public Environment environment;
    [JsonInclude]public CardCategory category;
    [JsonInclude]public CostType costType;
    [JsonInclude]public float cost;
    [JsonInclude]public string name;
    [JsonInclude]public string type;
    [JsonInclude]public string desc;
    [JsonInclude]public int atk;
    [JsonInclude]public int def;

    public CardStats()
    {
        environment = Environment.Forest;
        category = CardCategory.Creature;
        costType = CostType.Normal;
        cost = 1;
        name = "";
        type = "";
        desc = "";
        atk = 0;
        def = 0;
    }
}

public partial class Card : Panel
{
    public CardStats stats;
    LineEdit nameLabel;
    LineEdit typeLabel;
    string typeBuffer;
    TextEdit descLabel;
    Label atkLabel;
    Label defLabel;
    StyleBoxFlat background;
    // HBoxContainer costIcons;
    Panel costPanel;
    StyleBoxFlat costBackground;
    TextureRect sacrificeTexture;
    Label costLabel;
    AtlasTexture iconsAtlas;
    TextureRect versoTexture;

    const string imagePath = "res://Images/";
    TextureRect imageRect;

    [Export]Color[] mainColours;
    [Export]Color[] secondaryColours;

    public static Card CreateCard(PackedScene cardScene, CardStats stats, SelectCardEventHandler selectCard)
    {
        Card card = cardScene.Instantiate<Card>();
        card.stats = stats;
        card.SelectCard += selectCard;

        return card;
    }

    public override void _Ready()
    {
        nameLabel = GetNode<LineEdit>("Infos/NamePanel/Label");
        typeLabel = GetNode<LineEdit>("Infos/DescPanel/Type");
        descLabel = GetNode<TextEdit>("Infos/DescPanel/Desc");
        atkLabel = GetNode<Label>("Infos/AtkLabel");
        defLabel = GetNode<Label>("Infos/DefLabel");
        background = (StyleBoxFlat)GetThemeStylebox("panel").Duplicate();
        // costIcons = GetNode<HBoxContainer>("Infos/NamePanel/Cost");
        costPanel = GetNode<Panel>("Infos/NamePanel/Control/Panel");
        costBackground = (StyleBoxFlat)costPanel.GetThemeStylebox("panel").Duplicate();
        sacrificeTexture = GetNode<TextureRect>("Infos/NamePanel/Control/SacrificeIcon");
        costLabel = GetNode<Label>("Infos/NamePanel/Control/Label");
        versoTexture = GetNode<TextureRect>("Verso");

        imageRect = GetNode<TextureRect>("Infos/Image");

        iconsAtlas = new AtlasTexture();
        iconsAtlas.Atlas = GD.Load<Texture2D>("res://Resources/icons.png");

        nameLabel.Text = stats.name;
        NameChanged(stats.name);
        typeLabel.Text = stats.type;
        descLabel.Text = stats.desc;

        typeBuffer = stats.type;
        UpdateValues();
        UpdateEnv();
        UpdateImage();
        UpdateTrap();
        ResizeFont();
    }

    public void UpdateValues()
    {
        atkLabel.Text = stats.atk.ToString();
        defLabel.Text = stats.def.ToString();
    }

    public void UpdateEnv()
    {
        background.BorderColor = mainColours[(int)stats.environment];
        background.BgColor = secondaryColours[(int)stats.environment];
        AddThemeStyleboxOverride("panel", background);
        UpdateCost();
        versoTexture.Texture = iconsAtlas;
    }

    public Color GetEnvColour()
    {
        return background.BorderColor;
    }

    
    public void UpdateCost()
    {
        iconsAtlas.Region = new Rect2(0, (int)stats.environment * 20, 20, 20);
        costPanel.Visible = stats.costType == CostType.Normal;
        sacrificeTexture.Visible = stats.costType == CostType.Sacrifice;
        if (stats.costType == CostType.Normal)
        {
            costBackground.BgColor = mainColours[(int)stats.environment];
            costPanel.AddThemeStyleboxOverride("panel", costBackground);
        }

        costLabel.Text = stats.cost.ToString();
    }


    // cost with icons instead of numbers //

    // public void UpdateCost()
    // {
    //     iconsAtlas.Region = new Rect2(0, (int)stats.environment * 20, 20, 20);
    //     foreach(Node node in costIcons.GetChildren())
    //     {
    //         node.QueueFree();
    //     }
    //     Stack<TextureRect> stack = new Stack<TextureRect>();

    //     for (float i = stats.cost; i > 0; i--)
    //     {
    //         TextureRect rect = new TextureRect() {
    //             Size = new Vector2(20, 20),
    //             Texture = GetIconTexture(i)
    //         };
    //         stack.Push(rect);
    //     }
    //     foreach(TextureRect rect in stack)
    //         costIcons.AddChild(rect);
    // }
    // private Texture2D GetIconTexture(float i)
    // {
    //     if (i < 1)
    //     {
    //         int envPos = (int)stats.environment * 20;
    //         AtlasTexture texture = (AtlasTexture)iconsAtlas.Duplicate();
    //         int offset = 20;
    //         if (i == 0.5)
    //             offset = 40;
    //         else if (i == 0.25)
    //             offset = 60;
    //         texture.Region = new Rect2(offset, envPos, 20, 20);
    //         return texture;
    //     }
    //     return iconsAtlas;
    // }

    private Texture2D FileToTexture(string filePath)
    {
        Image image = Image.LoadFromFile(filePath);
        return ImageTexture.CreateFromImage(image);
    }

    private void UpdateImage()
    {
        string filePath = imagePath + stats.name + ".png";
        if (FileAccess.FileExists(filePath))
        {
            imageRect.Texture = FileToTexture(filePath);
            return;
        }

        imageRect.Texture = FileToTexture(imagePath + "default.png");
    }

    public void UpdateTrap()
    {
        atkLabel.Visible = stats.category == CardCategory.Creature;
        defLabel.Visible = stats.category == CardCategory.Creature;
        typeLabel.Editable = stats.category == CardCategory.Creature;

        if(stats.category == CardCategory.Trap || stats.category == CardCategory.ContinuousTrap)
        {
            typeBuffer = stats.type;
            stats.type = stats.category == CardCategory.Trap ? "Piége" : "Piége continu";
            typeLabel.Text = stats.type;
        } else {
            stats.type = typeBuffer;
            typeLabel.Text = stats.type;
        }
    }

    public void FlipCard(bool recto)
    {
        if (recto)
        {
            versoTexture.Visible = false;
            GetNode<Control>("Infos").Visible = true;
            return;
        }
        GetNode<Control>("Infos").Visible = false;
        versoTexture.Visible = true;
    }

    public bool IsValid()
    {
        if (stats.desc == "" || stats.name == "" || stats.type == "")
            return false;
        return true;
    }

    private void ResizeFont()
    {
        int fontSize = 15;

        int value = fontSize * descLabel.Text.Length;
        while (value >= 555)
        {
            fontSize--;
            if (fontSize <= 10)
                break;
            value = fontSize * descLabel.Text.Length;
        }
        descLabel.AddThemeFontSizeOverride("font_size", fontSize);
    }

    private void _on_gui_input(InputEvent @event)
    {
        if (@event is InputEventMouseButton button)
        {
            if (button.ButtonIndex == MouseButton.Left && button.Pressed)
                SelectCard(this);
        }
    }

    public delegate void SelectCardEventHandler(Card card);
    private SelectCardEventHandler SelectCard;

    private void NameChanged(string text)
    {
        stats.name = text;
        int fontSize = nameLabel.GetThemeFontSize("Font");
        Vector2 stringSize = nameLabel.GetThemeFont("Font").GetStringSize(text, HorizontalAlignment.Left, -1, fontSize);
        while (stringSize.X > nameLabel.Size.X - fontSize)
        {
            fontSize--;
            nameLabel.AddThemeFontSizeOverride("font_size", fontSize);
            stringSize = nameLabel.GetThemeFont("Font").GetStringSize(text, HorizontalAlignment.Left, -1, fontSize);
        }
        UpdateImage();
    }
    private void TypeChanged(string text)
    {
        stats.type = text;
    }
    private void DescChanged()
    {
        stats.desc = descLabel.Text;
        ResizeFont();
        // if (descLabel.Text.Length > 67)
        //     descLabel.Text = descLabel.Text.Substring(0, 67);
    }

    private void EditingToggled(bool toggled)
    {
        if(toggled)
            SelectCard(this);
    }
}
