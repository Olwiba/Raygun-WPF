# Raygun WPF Demo Projects

This repository contains two identical WPF applications demonstrating Raygun crash reporting integration:

## 📁 Project Structure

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

## ⚙️ Configuration

Both projects use `.env` files for API key configuration:

1. Edit the `.env` file in the respective project directory
2. Replace `RAYGUN_API_KEY=paste_your_api_key_here` with your actual Raygun API key
3. The `.env` files are git-ignored for security

## 🧪 Testing Raygun Integration

Both working versions include:

1. **Throw Unhandled Exception** - Tests automatic exception capture
2. **Send Manual Exception** - Tests manual exception reporting with custom data and tags

## 📊 Key Differences

| Feature | .NET 10 | .NET Framework 4.8 |
|---------|---------|-------------------|
| Raygun Package | ✅ `Mindscape.Raygun4Net.NetCore` | ✅ `Mindscape.Raygun4Net` |
| Raygun API | ✅ Modern async (`SendAsync`) | ⚠️ Legacy sync (`Send`) |
| Modern .NET Features | ✅ Latest language features | ⚠️ Limited to C# 7.3 |
| Performance | ✅ Better performance | ⚠️ Legacy performance |
| Long-term Support | ✅ Current | ⚠️ Legacy framework |

## 🔧 .NET 10 Solution Found!

The key was using the correct Raygun package:

1. **Wrong Package**: `Mindscape.Raygun4Net` (Legacy .NET Framework only)
2. **Correct Package**: `Mindscape.Raygun4Net.NetCore` (.NET Core/5+/10 compatible)
3. **Modern API**: Uses `RaygunSettings` and async methods (`SendAsync`)

## 📝 Notes

- The .NET Framework version demonstrates the legacy Raygun implementation
- The .NET 10 version shows modern .NET structure with updated Raygun .NET Core package
- Both projects have identical UI and functionality
- This demonstrates successful .NET ecosystem migration with the correct packages
- Key lesson: Always check for .NET Core/Modern versions of legacy packages
