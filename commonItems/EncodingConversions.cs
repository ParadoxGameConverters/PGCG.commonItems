using System;
using System.Text;

namespace commonItems;

public static class EncodingConversions {
	private static readonly Encoding Windows1252Encoding = CodePagesEncodingProvider.Instance.GetEncoding(1252)
		?? throw new InvalidOperationException("Windows-1252 encoding is not available.");

	public static string ConvertUTF8ToASCII(string utf8String) {
		return Encoding.ASCII.GetString(Encoding.Convert(Encoding.UTF8, Encoding.ASCII, Encoding.UTF8.GetBytes(utf8String)));
	}

	public static string ConvertUTF8ToWin1252(string utf8String) {
		return Windows1252Encoding.GetString(Windows1252Encoding.GetBytes(utf8String));
	}
}