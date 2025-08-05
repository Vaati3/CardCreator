using Godot;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;

public partial class CardCollection : Control
{
    GridContainer cards;
    PackedScene cardScene;

    Card selectedCard = null;

    OptionButton envMenu;
    OptionButton costTypeMenu;
    Label costLabel;
    Button minusCost;
    Button plusCost;
    Label atkLabel;
    Button minusAtk;
    Label defLabel;
    Button minusDef;

    OptionButton catMenu;
    ScrollBar scroll;

    SubViewportContainer exportContainer;
    SubViewport exportViewport;
    GridContainer exportGrid;

    const string filename = "cards.txt";
    const string exportFolder = "res://ExportedCard/";
    const string path = "res://";

    public override void _Ready()
    {
        cards = GetNode<GridContainer>("Scroll/Cards");
        envMenu = GetNode<OptionButton>("SidePanel/VBox/Env");
        costTypeMenu = GetNode<OptionButton>("SidePanel/VBox/CostType");
        atkLabel = GetNode<Label>("SidePanel/VBox/Atk/AtkLabel");
        minusAtk = GetNode<Button>("SidePanel/VBox/Atk/-");
        defLabel = GetNode<Label>("SidePanel/VBox/Def/DefLabel");
        minusDef = GetNode<Button>("SidePanel/VBox/Def/-");
        costLabel = GetNode<Label>("SidePanel/VBox/Cost/CostLabel");
        minusCost = GetNode<Button>("SidePanel/VBox/Cost/-");
        plusCost = GetNode<Button>("SidePanel/VBox/Cost/+");
        catMenu = GetNode<OptionButton>("SidePanel/VBox/Category");
        scroll = GetNode<ScrollContainer>("Scroll").GetVScrollBar();
        exportContainer = GetNode<SubViewportContainer>("ExportContainer");
        exportViewport = GetNode<SubViewport>("ExportContainer/SubViewport");
        exportGrid = GetNode<GridContainer>("ExportContainer/SubViewport/GridContainer");

        cardScene = GD.Load<PackedScene>("res://Card.tscn");

        Load();
        
        FillMenu(envMenu, typeof(Environment));
        FillMenu(costTypeMenu, typeof(CostType));
        FillMenu(catMenu, typeof(CardCategory));

        scroll.Changed += ScrollChanged;
    }

    private void FillMenu(OptionButton optionButton, Type enumType)
    {
        int id = 0;
        foreach(string name in Enum.GetNames(enumType))
        {
            optionButton.AddItem(name, id);
            id++;
        }
    }

    private void AddCard()
    {
        Card card = Card.CreateCard(cardScene, new CardStats(), SelectCard);
        cards.AddChild(card);
        SelectCard(card);

        scroll.Value = scroll.MaxValue;
    }

    private void SelectCard(Card card)
    {
        if (selectedCard == null)
        {
            GetNode<Button>("SidePanel/VBox/Delete").Disabled = false;
            GetNode<Button>("SidePanel/VBox/Atk/+").Disabled = false;
            GetNode<Button>("SidePanel/VBox/Def/+").Disabled = false;
            envMenu.Disabled = false;
            costTypeMenu.Disabled = false;
            catMenu.Disabled = false;
        }
        if (selectedCard == card)
            return;
        selectedCard = card;
        envMenu.Select((int)selectedCard.stats.environment);
        costTypeMenu.Select((int)selectedCard.stats.costType);
        catMenu.Select((int)selectedCard.stats.category);
        UpdateValues();
    }

    private void UpdateValues()
    {
        atkLabel.Text = selectedCard.stats.atk.ToString();
        minusAtk.Disabled = selectedCard.stats.atk <= 0;
        defLabel.Text = selectedCard.stats.def.ToString();
        minusDef.Disabled = selectedCard.stats.def <= 0;

        costLabel.Text = selectedCard.stats.cost.ToString();
        minusCost.Disabled = selectedCard.stats.cost <= 0;
        plusCost.Disabled = selectedCard.stats.cost >= 9;

        selectedCard.UpdateValues();
    }

    private void Save()
    {
        FileAccess file = FileAccess.Open(path + filename, FileAccess.ModeFlags.Write);
        foreach(Node node in cards.GetChildren())
        {
            if (node is Card card)
            {
                if (card.IsValid())
                    file.StoreLine(JsonSerializer.Serialize(card.stats));
            }
        }
        file.Close();
    }

    private void Load()
    {
        FileAccess file = FileAccess.Open(path + filename, FileAccess.ModeFlags.Read);
        if (file == null)
            return;
        string line = file.GetLine();
        while (line != "")
        {
            cards.AddChild(Card.CreateCard(cardScene, JsonSerializer.Deserialize<CardStats>(line), SelectCard));
            line = file.GetLine();
        }
        file.Close();
    }

    private void Sort(bool sortEnv = false)
    {
        List<Card> buffer = new List<Card>();
        foreach(Node node in cards.GetChildren())
        {
            if (node is Card card)
            {
                buffer.Add(card);
            }
            cards.RemoveChild(node);
        }
        buffer.Sort((a, b) => a.stats.name.CompareTo(b.stats.name));
        if (sortEnv)
            buffer = buffer.OrderBy(a => (int)a.stats.environment).ThenBy(a => (int)a.stats.category).ToList();
        foreach(Card card in buffer)
        {
            cards.AddChild(card);
        }
    }

    private void SortAlpha()
    {
        Sort();
    }
    private void SortEnv()
    {
        Sort(true);
    }

    private void SelectEnv(int index)
    {
        selectedCard.stats.environment = (Environment)index;
        selectedCard.UpdateEnv();
    }

    private void SelectCostType(int index)
    {
        selectedCard.stats.costType = (CostType)index;
        selectedCard.UpdateCost();
    }

    private void SelectCategory(int index)
    {
        selectedCard.stats.category = (CardCategory)index;
        selectedCard.UpdateTrap();
    }

    private void DeleteCard()
    {
        selectedCard.QueueFree();
        GetNode<Button>("SidePanel/VBox/Delete").Disabled = true;
        GetNode<Button>("SidePanel/VBox/Atk/+").Disabled = true;
        GetNode<Button>("SidePanel/VBox/Def/+").Disabled = true;
        envMenu.Disabled = true;
        costTypeMenu.Disabled = true;
        catMenu.Disabled = true;
        atkLabel.Text = "0";
        minusAtk.Disabled = true;
        defLabel.Text = "0";
        minusDef.Disabled = true;
        costLabel.Text = "0";
        minusCost.Disabled = true;
        plusCost.Disabled = true;
        selectedCard = null;
    }

    private async Task GeneratePage(int page)
    {
        await ToSignal(GetTree().CreateTimer(0.2f), SceneTreeTimer.SignalName.Timeout);
        Image image = exportViewport.GetTexture().GetImage();
        image.SavePng(exportFolder + page + "Recto" + ".png");
        exportGrid.Scale = new Vector2(-1, 1);
        foreach(Node exportedNode in exportGrid.GetChildren())
        {
            if (exportedNode is Card card)
                card.FlipCard(false);
        }
        await ToSignal(GetTree().CreateTimer(1.2f), SceneTreeTimer.SignalName.Timeout);
        image = exportViewport.GetTexture().GetImage();
        image.SavePng(exportFolder + page + "Verso" + ".png");
        exportGrid.Scale = new Vector2(1, 1);;
        foreach(Node exportedNode in exportGrid.GetChildren())
        {
            if (exportedNode is Card card)
                card.FlipCard(true);
            exportGrid.RemoveChild(exportedNode);
            cards.AddChild(exportedNode);
        }
    }

    private async void ExportCards()
    {
        exportContainer.Visible = true;

        int i = 0;
        int page = 0;
        foreach(Node node in cards.GetChildren())
        {
            cards.RemoveChild(node);
            exportGrid.AddChild(node);
            if (i >= 15)
            {
                await GeneratePage(page);
                i = 0;
                page++;
            } else
                i++;
        }
        if (exportGrid.GetChildCount() > 0)
            await GeneratePage(page);
        
        exportContainer.Visible = false;
    }

    private void AddCost()
    {
        selectedCard.stats.cost += 0.25f;
        UpdateValues();
        selectedCard.UpdateCost();
    }
    private void SubCost()
    {
        selectedCard.stats.cost -= 0.25f;
        UpdateValues();
        selectedCard.UpdateCost();
    }

    private void AddAtk()
    {
        selectedCard.stats.atk++;
        UpdateValues();
    }
    private void SubAtk()
    {
        selectedCard.stats.atk--;
        UpdateValues();
    }

    private void AddDef()
    {
        selectedCard.stats.def++;
        UpdateValues();
    }
    private void SubDef()
    {
        selectedCard.stats.def--;
        UpdateValues();
    }

    private void ScrollChanged()
    {
        scroll.Value = scroll.MaxValue;
    }
}
