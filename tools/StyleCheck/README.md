# andyruwruw Go-Go Town Mod Style Check

Just my own tool for linting my mods, little things I like that `dotnet format` can't check. It only reads source, so it needs no game install.

A mod opts in with `<StrictStyle>true</StrictStyle>` in its csproj, and to `OrderRule` with `<StrictOrder>true</StrictOrder>`. Without them, only the number of places is printed and nothing fails.

Usage:

```powershell
 # check one mod, exit code 1 when it breaks a rule it follows
dotnet run --project tools\StyleCheck -- SaveData
# correct what the rules it follows can
dotnet run --project tools\StyleCheck -- SaveData --fix    
# a mod outside this repo, by its folder
dotnet run --project tools\StyleCheck -- path\to\andyruwruw.MyMod
# also show the rules it doesn't follow yet
dotnet run --project tools\StyleCheck -- StoragePlus --list  
```
