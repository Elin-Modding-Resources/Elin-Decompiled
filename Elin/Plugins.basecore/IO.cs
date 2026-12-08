using System;
using System.IO;
using System.Security.Permissions;
using System.Text;
using Ionic.Zip;
using LZ4;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using UnityEngine;

public class IO
{
	public enum Compression
	{
		LZ4,
		None
	}

	public class LimitedStream : Stream
	{
		private readonly Stream s;

		private long left;

		public override bool CanRead => s.CanRead;

		public override bool CanSeek => s.CanSeek;

		public override bool CanWrite => s.CanWrite;

		public override long Length => s.Length;

		public override long Position
		{
			get
			{
				return s.Position;
			}
			set
			{
				s.Position = value;
			}
		}

		public LimitedStream(Stream s, long left)
		{
			this.s = s;
			this.left = left;
		}

		public override void Flush()
		{
			s.Flush();
		}

		public override int Read(byte[] buffer, int offset, int count)
		{
			return s.Read(buffer, offset, count);
		}

		public override long Seek(long offset, SeekOrigin origin)
		{
			return s.Seek(offset, origin);
		}

		public override void SetLength(long value)
		{
			s.SetLength(value);
		}

		public override void Write(byte[] buffer, int offset, int count)
		{
			if ((left -= count) < 0)
			{
				throw new IOException("#io Stream limit exceeded");
			}
			s.Write(buffer, offset, count);
		}

		protected override void Dispose(bool disposing)
		{
			if (disposing)
			{
				s.Dispose();
			}
			base.Dispose(disposing);
		}
	}

	public static string log;

	public static JsonSerializerSettings jsReadGeneral = new JsonSerializerSettings
	{
		NullValueHandling = NullValueHandling.Ignore,
		DefaultValueHandling = DefaultValueHandling.Ignore,
		PreserveReferencesHandling = PreserveReferencesHandling.Objects,
		TypeNameHandling = TypeNameHandling.Auto,
		Error = OnError
	};

	public static JsonSerializerSettings jsWriteGeneral = new JsonSerializerSettings
	{
		NullValueHandling = NullValueHandling.Ignore,
		DefaultValueHandling = DefaultValueHandling.Ignore,
		PreserveReferencesHandling = PreserveReferencesHandling.Objects,
		TypeNameHandling = TypeNameHandling.Auto,
		ContractResolver = ShouldSerializeContractResolver.Instance,
		Error = OnError
	};

	public static JsonSerializerSettings jsWriteConfig = new JsonSerializerSettings
	{
		NullValueHandling = NullValueHandling.Ignore,
		DefaultValueHandling = DefaultValueHandling.Populate,
		PreserveReferencesHandling = PreserveReferencesHandling.Objects,
		TypeNameHandling = TypeNameHandling.Auto,
		ContractResolver = ShouldSerializeContractResolver.Instance,
		Error = OnError
	};

	public static Formatting formatting = Formatting.Indented;

	public static TextureImportSetting.Data importSetting = new TextureImportSetting.Data();

	public static JsonSerializerSettings dpSetting = new JsonSerializerSettings
	{
		NullValueHandling = NullValueHandling.Ignore,
		DefaultValueHandling = DefaultValueHandling.Include,
		PreserveReferencesHandling = PreserveReferencesHandling.Objects,
		TypeNameHandling = TypeNameHandling.Auto,
		Error = OnError
	};

	public static Formatting dpFormat = Formatting.Indented;

	public static string TempPath => Application.persistentDataPath + "/Temp";

	public static void OnError(object sender, Newtonsoft.Json.Serialization.ErrorEventArgs args)
	{
	}

	public static void PrintLog()
	{
		if (!log.IsEmpty())
		{
			Debug.LogWarning(log);
			log = null;
		}
	}

	public static string GetJSON(object obj)
	{
		return JsonConvert.SerializeObject(obj, formatting, jsWriteGeneral);
	}

	public static T LoadJSON<T>(string json)
	{
		return JsonConvert.DeserializeObject<T>(json, jsReadGeneral);
	}

	public static void SaveFile(string path, object obj, bool compress = false, JsonSerializerSettings setting = null)
	{
		string text = JsonConvert.SerializeObject(obj, formatting, setting ?? jsWriteGeneral);
		CreateDirectory(Path.GetDirectoryName(path));
		Debug.Log("#io SaveFile;" + path);
		if (compress)
		{
			Compress(path, text);
		}
		else
		{
			File.WriteAllText(path, text);
		}
	}

	public static void SaveText(string path, string text)
	{
		CreateDirectory(Path.GetDirectoryName(path));
		Debug.Log("#io SaveFile;" + path);
		File.WriteAllText(path, text);
	}

	public static void SaveTextArray(string path, string[] text)
	{
		CreateDirectory(Path.GetDirectoryName(path));
		Debug.Log("#io SaveFile;" + path);
		File.WriteAllLines(path, text);
	}

	public static T LoadFile<T>(string path, bool compress = false, JsonSerializerSettings setting = null)
	{
		return LoadFile<T>(path, compress, setting, int.MaxValue);
	}

	public static T LoadFile<T>(string path, bool compress, JsonSerializerSettings setting, int maxChars)
	{
		if (!File.Exists(path))
		{
			Debug.Log("#io File does not exist:" + path);
			return default(T);
		}
		if (new FileInfo(path).Length > maxChars)
		{
			throw new IOException("#io Too large:" + path);
		}
		string value = (IsCompressed(path) ? Decompress(path, maxChars) : File.ReadAllText(path));
		Debug.Log("#io LoadFile;" + path);
		return JsonConvert.DeserializeObject<T>(value, setting ?? jsReadGeneral);
	}

	public static T LoadStreamJson<T>(MemoryStream stream, JsonSerializerSettings setting = null)
	{
		stream.Position = 0L;
		string value = "";
		using (StreamReader streamReader = new StreamReader(stream))
		{
			value = streamReader.ReadToEnd();
		}
		return JsonConvert.DeserializeObject<T>(value, setting ?? jsReadGeneral);
	}

	public static void WriteLZ4(string _path, byte[] _bytes, Compression compression = Compression.None)
	{
		byte[] bytes = ((compression == Compression.LZ4) ? LZ4Codec.Wrap(_bytes, 0, _bytes.Length) : _bytes);
		for (int i = 0; i < 5; i++)
		{
			string path = _path + ((i == 0) ? "" : (".b" + i));
			try
			{
				File.WriteAllBytes(path, bytes);
				break;
			}
			catch (Exception message)
			{
				Debug.Log(message);
			}
		}
	}

	public static byte[] ReadLZ4(string _path, int size, Compression compression)
	{
		for (int i = 0; i < 5; i++)
		{
			string text = _path + ((i == 0) ? "" : (".b" + i));
			if (!File.Exists(text))
			{
				Debug.Log("Couldn't find:" + text);
				continue;
			}
			byte[] array = File.ReadAllBytes(text);
			if (compression == Compression.LZ4 && array.Length >= 8 && BitConverter.ToInt32(array, 0) == size)
			{
				try
				{
					byte[] array2 = LZ4Codec.Unwrap(array);
					if (array2.Length == size)
					{
						return array2;
					}
				}
				catch (Exception message)
				{
					Debug.Log(message);
				}
			}
			if (array.Length == size)
			{
				return array;
			}
		}
		return null;
	}

	public static byte[] ReadLZ4(byte[] bytes)
	{
		try
		{
			return LZ4Codec.Unwrap(bytes);
		}
		catch
		{
			Debug.Log("Exception: Failed to unwrap:");
			return bytes;
		}
	}

	public static bool IsCompressed(string path)
	{
		using FileStream fileStream = File.OpenRead(path);
		if (fileStream.Length == 0L)
		{
			return false;
		}
		bool flag;
		while (true)
		{
			switch (fileStream.ReadByte())
			{
			case 9:
			case 10:
			case 13:
			case 32:
			case 187:
			case 191:
			case 239:
				continue;
			case -1:
				return false;
			case 34:
			case 45:
			case 48:
			case 49:
			case 50:
			case 51:
			case 52:
			case 53:
			case 54:
			case 55:
			case 56:
			case 57:
			case 91:
			case 102:
			case 110:
			case 116:
			case 123:
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			break;
		}
		return !flag;
	}

	public static void Compress(string path, string text)
	{
		Debug.Log("Compressing: " + path);
		using FileStream innerStream = new FileStream(path, FileMode.Create);
		using LZ4Stream stream = new LZ4Stream(innerStream, LZ4StreamMode.Compress);
		using StreamWriter streamWriter = new StreamWriter(stream);
		streamWriter.Write(text);
	}

	public static string Decompress(string path)
	{
		return Decompress(path, int.MaxValue);
	}

	public static string Decompress(string path, int maxChars)
	{
		string text = null;
		bool flag = false;
		try
		{
			using FileStream innerStream = new FileStream(path, FileMode.Open);
			using LZ4Stream stream = new LZ4Stream(innerStream, LZ4StreamMode.Decompress);
			using StreamReader streamReader = new StreamReader(stream);
			StringBuilder stringBuilder = new StringBuilder();
			char[] array = new char[65536];
			int num;
			while ((num = streamReader.Read(array, 0, array.Length)) > 0)
			{
				if (stringBuilder.Length + num > maxChars)
				{
					flag = true;
					break;
				}
				stringBuilder.Append(array, 0, num);
			}
			if (!flag)
			{
				return stringBuilder.ToString();
			}
		}
		catch (Exception message)
		{
			Debug.Log(message);
		}
		if (flag)
		{
			throw new IOException("#io: Too large:" + path);
		}
		Debug.Log("Cannot decompress:" + IsCompressed(path) + "/" + path);
		text = File.ReadAllText(path);
		Debug.Log((text.Length > 1000) ? (text[..1000] + "...") : text);
		return text.IsEmpty("");
	}

	public static void CopyDir(string sourceDirectory, string targetDirectory, Func<string, bool> funcExclude = null)
	{
		DirectoryInfo directoryInfo = new DirectoryInfo(sourceDirectory);
		DirectoryInfo target = new DirectoryInfo(targetDirectory);
		if (!directoryInfo.Exists)
		{
			Debug.Log("Source dir doesn't exist:" + directoryInfo.FullName);
		}
		else
		{
			_CopyDir(directoryInfo, target, funcExclude);
		}
	}

	public static void _CopyDir(DirectoryInfo source, DirectoryInfo target, Func<string, bool> funcExclude = null)
	{
		if (funcExclude == null || !funcExclude(source.Name))
		{
			Directory.CreateDirectory(target.FullName);
			FileInfo[] files = source.GetFiles();
			foreach (FileInfo fileInfo in files)
			{
				fileInfo.CopyTo(Path.Combine(target.FullName, fileInfo.Name), overwrite: true);
			}
			DirectoryInfo[] directories = source.GetDirectories();
			foreach (DirectoryInfo directoryInfo in directories)
			{
				DirectoryInfo target2 = target.CreateSubdirectory(directoryInfo.Name);
				_CopyDir(directoryInfo, target2, funcExclude);
			}
		}
	}

	public static void Copy(string fromPath, string toPath)
	{
		if (!File.Exists(fromPath))
		{
			Debug.Log("File does not exist:" + fromPath);
			return;
		}
		FileInfo fileInfo = new FileInfo(fromPath);
		DirectoryInfo directoryInfo = new DirectoryInfo(toPath);
		if (!Directory.Exists(directoryInfo.FullName))
		{
			CreateDirectory(directoryInfo.FullName);
		}
		File.Copy(fileInfo.FullName, directoryInfo.FullName + "/" + fileInfo.Name, overwrite: true);
	}

	public static void CopyAs(string fromPath, string toPath)
	{
		if (!File.Exists(fromPath))
		{
			Debug.LogError("File does not exist:" + fromPath);
		}
		else
		{
			File.Copy(fromPath, toPath, overwrite: true);
		}
	}

	public static void CopyAll(string fromPath, string toPath, bool overwrite = true)
	{
		CreateDirectory(toPath);
		string[] directories = Directory.GetDirectories(fromPath, "*", SearchOption.AllDirectories);
		for (int i = 0; i < directories.Length; i++)
		{
			Directory.CreateDirectory(directories[i].Replace(fromPath, toPath));
		}
		directories = Directory.GetFiles(fromPath, "*.*", SearchOption.AllDirectories);
		foreach (string text in directories)
		{
			string text2 = text.Replace(fromPath, toPath);
			if (overwrite || !File.Exists(text2))
			{
				File.Copy(text, text2, overwrite: true);
			}
		}
	}

	public static void DeleteFile(string path)
	{
		if (!File.Exists(path))
		{
			return;
		}
		try
		{
			File.Delete(path);
		}
		catch (Exception message)
		{
			Debug.LogError(message);
		}
	}

	public static void DeleteFiles(string path)
	{
		if (Directory.Exists(path))
		{
			FileInfo[] files = new DirectoryInfo(path).GetFiles();
			for (int i = 0; i < files.Length; i++)
			{
				files[i].Delete();
			}
		}
	}

	public static void CreateDirectory(string path)
	{
		if (!Directory.Exists(path))
		{
			Directory.CreateDirectory(path);
		}
	}

	public static void DeleteDirectory(string path)
	{
		path = path.Replace("\\\\?\\", "");
		if (!Directory.Exists(path))
		{
			return;
		}
		DirectoryInfo directoryInfo = new DirectoryInfo(path);
		try
		{
			new FileIOPermission(FileIOPermissionAccess.AllAccess, path).Demand();
			if (directoryInfo.Exists)
			{
				directoryInfo.Delete(recursive: true);
			}
		}
		catch (Exception message)
		{
			Debug.Log(message);
		}
	}

	public static void ExtractZip(string path, string dest, long maxBytes = 1073741824L, int maxEntries = 8192)
	{
		string text = Path.GetFullPath(dest).TrimEnd('/', '\\');
		char directorySeparatorChar = Path.DirectorySeparatorChar;
		string root = text + directorySeparatorChar;
		using ZipFile zipFile = ZipFile.Read(path);
		if (zipFile.Count > maxEntries)
		{
			throw new IOException("#io Too many zip entries:" + path);
		}
		long num = 0L;
		foreach (ZipEntry item in zipFile)
		{
			if (item.UncompressedSize < 0 || item.UncompressedSize > maxBytes - num)
			{
				throw new IOException("#io: Zip too large:" + path);
			}
			num += item.UncompressedSize;
			GetZipEntryPath(root, item.FileName);
		}
		foreach (ZipEntry item2 in zipFile)
		{
			string zipEntryPath = GetZipEntryPath(root, item2.FileName);
			if (item2.IsDirectory)
			{
				Directory.CreateDirectory(zipEntryPath);
				continue;
			}
			Directory.CreateDirectory(Path.GetDirectoryName(zipEntryPath));
			using (LimitedStream stream = new LimitedStream(new FileStream(zipEntryPath, FileMode.Create), maxBytes))
			{
				item2.Extract(stream);
			}
			maxBytes -= new FileInfo(zipEntryPath).Length;
		}
	}

	public static string GetZipEntryPath(string root, string name)
	{
		name = name.Replace('\\', '/');
		if (name.Length > 1 && name[1] == ':')
		{
			name = name[2..];
		}
		string fullPath = Path.GetFullPath(Path.Combine(root, name.TrimStart('/')));
		if (!fullPath.StartsWith(root, StringComparison.Ordinal))
		{
			throw new IOException("#io: Invalid zip entry:" + name);
		}
		return fullPath;
	}

	public static T Duplicate<T>(T t)
	{
		return JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(t, formatting, jsWriteGeneral), jsReadGeneral);
	}

	public static void CreateTempDirectory(string path = null)
	{
		CreateDirectory(path ?? TempPath);
	}

	public static void DeleteTempDirectory(string path = null)
	{
		DeleteDirectory(path ?? TempPath);
	}

	public static T LoadObject<T>(FileInfo file, object option = null) where T : UnityEngine.Object
	{
		return LoadObject<T>(file.FullName, option);
	}

	public static T LoadObject<T>(string _path, object option = null) where T : UnityEngine.Object
	{
		Type typeFromHandle = typeof(T);
		if (typeFromHandle == typeof(Sprite))
		{
			SpriteLoadOption spriteLoadOption = option as SpriteLoadOption;
			Texture2D texture2D = ((spriteLoadOption == null || !spriteLoadOption.mipmap.HasValue) ? LoadPNG(_path) : ImageLoader.Load(_path, FilterMode.Point, spriteLoadOption.mipmap));
			if (!texture2D)
			{
				return null;
			}
			return Sprite.Create(texture2D, new Rect(0f, 0f, texture2D.width, texture2D.height), spriteLoadOption?.pivot ?? new Vector2(0.5f, 0f), 100f) as T;
		}
		if (typeFromHandle == typeof(Texture2D))
		{
			return LoadPNG(_path) as T;
		}
		if (typeof(ExcelData).IsAssignableFrom(typeFromHandle))
		{
			T val = Activator.CreateInstance<T>();
			(val as ExcelData).path = _path;
			return val;
		}
		if (typeFromHandle == typeof(TextData))
		{
			return new TextData
			{
				lines = File.ReadAllLines(_path)
			} as T;
		}
		return null;
	}

	public static void SavePNG(Texture2D tex, string _path)
	{
		byte[] bytes = tex.EncodeToPNG();
		File.WriteAllBytes(_path, bytes);
	}

	public static Texture2D LoadPNG(string _path, FilterMode filter = FilterMode.Point)
	{
		return ImageLoader.LoadPNG(_path, filter);
	}

	public static T DeepCopy<T>(T target)
	{
		return JsonConvert.DeserializeObject<T>(JsonConvert.SerializeObject(target, dpFormat, dpSetting), dpSetting);
	}

	public static string[] LoadTextArray(string _path)
	{
		if (!File.Exists(_path))
		{
			_path += ".txt";
			if (!File.Exists(_path))
			{
				Debug.Log(_path);
				return Array.Empty<string>();
			}
		}
		return File.ReadAllLines(_path);
	}

	public static string LoadText(string _path)
	{
		string[] array = LoadTextArray(_path);
		string text = "";
		string[] array2 = array;
		foreach (string text2 in array2)
		{
			text = text + text2 + Environment.NewLine;
		}
		return text;
	}
}
