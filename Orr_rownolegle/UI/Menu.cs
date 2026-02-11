namespace Orr_rownolegle;

using System;
using System.Collections.Generic;

public class Menu
{
    private readonly string _title;
    private readonly List<MenuOption> _options;
    private int _selectedIndex = 0;

    public Menu(string title, List<MenuOption> options)
    {
        _title = title;
        _options = options;
    }

    public void Show()
    {
        Console.CursorVisible = false;

        while (true)
        {
            Console.Clear();
            Console.WriteLine(_title + "\n");

            for (int i = 0; i < _options.Count; i++)
            {
                if (i == _selectedIndex)
                {
                    Console.ForegroundColor = ConsoleColor.Green;
                    Console.WriteLine($"> {_options[i].Label}");
                    Console.ResetColor();
                }
                else
                {
                    Console.WriteLine($"  {_options[i].Label}");
                }
            }

            ConsoleKey key = Console.ReadKey(true).Key;

            switch (key)
            {
                case ConsoleKey.UpArrow:
                    _selectedIndex = (_selectedIndex == 0)
                        ? _options.Count - 1
                        : _selectedIndex - 1;
                    break;

                case ConsoleKey.DownArrow:
                    _selectedIndex = (_selectedIndex + 1) % _options.Count;
                    break;

                case ConsoleKey.Enter:
                    _options[_selectedIndex].OnSelect?.Invoke();
                    return;
            }
        }
    }
}
