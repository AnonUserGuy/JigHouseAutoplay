# JigHouseAutoplay

## Installation
- Install [BepInEx 5.x](https://docs.bepinex.dev/articles/user_guide/installation/index.html) in Jig House directory (where `ggj19.exe` is).
- Download `JigHouseAutoplay.dll` from the latest [release](https://github.com/AnonUserGuy/JigHouseAutoplay/releases/), and place it in ``<Jig House Installation>/BepinEx/plugins/``.

## Building 
### Prerequisites
- Jig House Executable
- Microsoft .NET SDK v4.7.2+
- Visual Studio 2022 (Optional)

### Steps
1. Clone this repository using ``git clone https://github.com/AnonUserGuy/JigHouseAutoplay.git``.
2. Copy the following from ``<Jig House directory>/ggj19_Data/Managed/`` into ``./lib/``:
    - ``Assembly-CSharp.dll``
4. Build
    - Using CLI:
      ```bash
      dotnet restore JigHouseAutoplay.sln
      dotnet build JigHouseAutoplay.sln
      ```
    - Using Visual Studio 2022:
       - Open JigHouseAutoplay.sln with Visual Studio 2022.
       - Set build mode to "release".
       - Build project.
5. Copy ``BopCustomTextures/BopCustomTextures/bin/Release/net472/JigHouseAutoplay.dll`` into ``<Bits & Bops Installation>/BepinEx/plugins/``.

### Configuration (Optional)
You can setup `JigHouseAutoplay.csproj.user` file next to `JigHouseAutoplay.csproj` with the `PostBuildCopyDestination` path set to automatically copy the new DLL after build:
```xml
<Project>
  <PropertyGroup>
    <PostBuildCopyDestination>&lt;Jig House directory&gt;/BepInEx/plugins</PostBuildCopyDestination>
  </PropertyGroup>
</Project>
``
