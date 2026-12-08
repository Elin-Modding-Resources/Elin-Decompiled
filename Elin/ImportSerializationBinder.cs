using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json.Serialization;
using UnityEngine;

public class ImportSerializationBinder : DefaultSerializationBinder
{
	private static HashSet<string> loaded = new HashSet<string>();

	private static HashSet<string> logged = new HashSet<string>();

	private static int count;

	public override Type BindToType(string assemblyName, string typeName)
	{
		Type type = null;
		try
		{
			if (IsLoaded(assemblyName))
			{
				type = base.BindToType(assemblyName, typeName);
			}
		}
		catch (Exception)
		{
		}
		if (type != null && IsGameType(type))
		{
			return type;
		}
		if (logged.Count < 100 && logged.Add(typeName + ", " + assemblyName))
		{
			Debug.Log("#import type:" + typeName + ", " + assemblyName);
		}
		return typeof(UnknownTypePlaceholder);
	}

	private static bool IsLoaded(string name)
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		if (assemblies.Length != count)
		{
			loaded = new HashSet<string>(assemblies.Select((Assembly a) => a.GetName().Name));
			count = assemblies.Length;
		}
		if (name != null)
		{
			return loaded.Contains(name);
		}
		return false;
	}

	private static bool IsGameType(Type type)
	{
		if (type.IsArray)
		{
			return IsGameType(type.GetElementType());
		}
		if (type.IsGenericType)
		{
			if (type.Namespace == "System.Collections.Generic")
			{
				return type.GetGenericArguments().All(IsGameType);
			}
			return false;
		}
		if (type.IsPrimitive || type == typeof(string))
		{
			return true;
		}
		if (typeof(UnityEngine.Object).IsAssignableFrom(type))
		{
			return false;
		}
		string name = type.Assembly.GetName().Name;
		if (!(name == "Elin") && !name.StartsWith("Plugins"))
		{
			return type.Assembly.GetReferencedAssemblies().Any((AssemblyName a) => a.Name == "Elin");
		}
		return true;
	}
}
