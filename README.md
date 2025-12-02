![](https://camo.githubusercontent.com/dfbc3b5021984c7f9c4f82b92b99f4efa40cb6921f015c53207876399ba10339/68747470733a2f2f6173736574732d676c6f62616c2e776562736974652d66696c65732e636f6d2f3565323730316234313662366431373666353030373738312f3633343462626634326331333838623966333461356336665f6c6f676f2d636f6c6f75722d7374796c697365642d322e737667)
# Raygun WPF examples

This repository contains two identical WPF applications demonstrating Raygun crash reporting integration:

## Project Structure

### `/net-10/` - .NET 10 Version
- **Target Framework**: .NET 10
- **Status**: ✅ **Working** - Uses modern Raygun .NET Core package
- **Package**: `Mindscape.Raygun4Net.NetCore 11.2.4`
- **Features**: Modern async API with `RaygunSettings` and `SendAsync()`

### `/net-framework/` - .NET Framework Version  
- **Target Framework**: .NET Framework 4.8
- **Status**: ✅ **Working** - Full Raygun integration
- **Features**: Complete crash reporting with unhandled and manual exception handling

## 🚀 Getting Started

### .NET Framework Version (Recommended)
```bash
cd net-framework
dotnet run
```

### .NET 10 Version (Modern .NET)
```bash
cd net-10
dotnet run  # Uses modern Raygun .NET Core package
```

## Configuration

Both projects use `.env` files for API key configuration:

1. Edit the `.env` file in the respective project directory
2. Replace `RAYGUN_API_KEY=paste_your_api_key_here` with your actual Raygun API key
3. The `.env` files are git-ignored for security

## Testing Raygun Integration

Both working versions include:

1. **Throw Unhandled Exception** - Tests automatic exception capture
2. **Send Manual Exception** - Tests manual exception reporting with custom data and tags
3. **Prototype WPF RUM** - A prototype of a WPF RUM service to get some basic RUM data wired up
4. **Segmentation** - Added some controls to show various segmentation examples

## Notes

- The .NET Framework version demonstrates the legacy Raygun implementation
- The .NET 10 version shows modern .NET structure with updated Raygun .NET Core package
- Both projects have identical UI and functionality
