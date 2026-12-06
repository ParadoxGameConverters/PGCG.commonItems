using System;

namespace commonItems.Mods;

public struct ModFSFileInfo(bool fromMod, string relativePath, string absolutePath) : IEquatable<ModFSFileInfo> {
	public bool FromMod = fromMod;
	public readonly string RelativePath = relativePath;
	public readonly string AbsolutePath = absolutePath;

	public bool Equals(ModFSFileInfo other) {
		return FromMod == other.FromMod &&
		       RelativePath == other.RelativePath &&
		       AbsolutePath == other.AbsolutePath;
	}

	public override bool Equals(object? obj) {
		return obj is ModFSFileInfo other && Equals(other);
	}

	public override int GetHashCode() {
		return HashCode.Combine(FromMod, RelativePath, AbsolutePath);
	}

	public static bool operator ==(ModFSFileInfo lhs, ModFSFileInfo rhs) => lhs.Equals(rhs);
	public static bool operator !=(ModFSFileInfo lhs, ModFSFileInfo rhs) => !lhs.Equals(rhs);
}