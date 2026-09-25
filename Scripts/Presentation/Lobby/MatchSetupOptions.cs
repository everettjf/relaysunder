using Godot;
using System;
using System.Collections.Generic;
namespace SignalFront;
public partial class Main
{
    private static readonly int[] StartingFundsOptions={1200,5000,10000};
    private int startingFunds=5000;
    private readonly List<OptionButton> fundsChoices=new();
    private OptionButton StartingFundsChoice()
    {
        var choice=new OptionButton{CustomMinimumSize=new(150,30)};
        foreach(int amount in StartingFundsOptions)choice.AddItem(amount.ToString("N0"));
        choice.Select(Array.IndexOf(StartingFundsOptions,startingFunds));fundsChoices.Add(choice);
        choice.ItemSelected+=index=>SetStartingFunds(StartingFundsOptions[(int)index]);
        return choice;
    }
    private void SetStartingFunds(int amount)
    {
        startingFunds=Array.IndexOf(StartingFundsOptions,amount)>=0?amount:5000;
        foreach(var choice in fundsChoices)choice.Select(Array.IndexOf(StartingFundsOptions,startingFunds));
    }
}
