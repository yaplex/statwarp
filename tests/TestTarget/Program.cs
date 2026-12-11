// A tiny fake "game" to practise on safely.
// Keys: + earn 10, - spend 10, q quit. Lines on stdin work too ("+", "-", "q").
// The money lives in a heap object, like it would in a real game.

var wallet = new Wallet { Money = 1000 };
Console.WriteLine($"TestTarget PID {Environment.ProcessId}. Money: {wallet.Money}");

while (true)
{
    char key = Console.IsInputRedirected
        ? (Console.ReadLine() ?? "q").FirstOrDefault('?')
        : Console.ReadKey(true).KeyChar;

    switch (key)
    {
        case '+': wallet.Money += 10; break;
        case '-': wallet.Money -= 10; break;
        case 'q': return;
    }
    Console.WriteLine($"Money: {wallet.Money}");
}

class Wallet
{
    public int Money;
}
