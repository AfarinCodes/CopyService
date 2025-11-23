using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Illumina.RunCopyService.Utility;

public class Reflection
{
	public static void GetMembers(Type type, string name, Action<string, string> action, int indent = 0)
	{
		FieldInfo[] fields = type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (FieldInfo fieldInfo in fields)
		{
			string fieldName = (string.IsNullOrEmpty(name) ? fieldInfo.Name : (name + "." + fieldInfo.Name));
			string fieldType = fieldInfo.FieldType.Name;
			if (fieldInfo.FieldType.IsEnum)
			{
				fieldType += ":";
				fieldType = fieldInfo.FieldType.GetEnumValues().Cast<object>().Aggregate(fieldType, (string current, object e) => current + " " + e);
			}
			if (fieldInfo.IsPublic)
			{
				action(fieldName, fieldType);
			}
			if (fieldInfo.FieldType.Name != "String" && fieldInfo.FieldType.IsClass)
			{
				GetMembers(fieldInfo.FieldType, fieldName, action, indent + 1);
			}
		}
	}

	public static void SetMembers(string name, string value, object t)
	{
		string[] names = (name.Contains(".") ? name.Split('.') : new string[1] { name });
		if (names.Length < 1)
		{
			return;
		}
		FieldInfo field = t.GetType().GetFields().FirstOrDefault((FieldInfo xx) => xx.Name.ToLower() == names[0].ToLower());
		if (null == field)
		{
			PropertyInfo prop = t.GetType().GetProperties().FirstOrDefault((PropertyInfo xx) => xx.Name.ToLower() == names[0].ToLower());
			bool wasSet = false;
			if (null != prop)
			{
				if (prop.PropertyType.IsArray)
				{
					List<string> propVals = value.Split(',').ToList();
					Array myArray = Array.CreateInstance(prop.PropertyType.GetElementType(), propVals.Count);
					for (int pvi = 0; pvi < propVals.Count; pvi++)
					{
						myArray.SetValue(Convert.ChangeType(propVals[pvi], prop.PropertyType.GetElementType()), pvi);
					}
					prop.SetValue(t, myArray, null);
					wasSet = true;
				}
				else
				{
					prop.SetValue(t, Convert.ChangeType(value, prop.PropertyType), null);
					wasSet = true;
				}
			}
			if (wasSet)
			{
				return;
			}
			throw new ApplicationException("Invalid command line parameter [" + name + "]");
		}
		if (names.Length > 1)
		{
			SetMembers(string.Join(".", names, 1, names.Length - 1), value, field.GetValue(t));
			return;
		}
		bool wasSet2 = false;
		if (field.FieldType.IsArray)
		{
			if (field.FieldType.GetElementType().IsEnum)
			{
				List<string> enums = value.ToLower().Split(',').ToList();
				Array myArray2 = Array.CreateInstance(field.FieldType.GetElementType(), enums.Count);
				for (int ei = 0; ei < enums.Count; ei++)
				{
					foreach (object ee in field.FieldType.GetElementType().GetEnumValues())
					{
						if (string.Compare(ee.ToString().ToLower(), enums[ei].ToLower(), StringComparison.Ordinal) == 0)
						{
							myArray2.SetValue(Convert.ChangeType(ee, field.FieldType.GetElementType()), ei);
							field.SetValue(t, myArray2);
							wasSet2 = true;
						}
					}
				}
			}
			else
			{
				List<string> arrayEntries = value.ToLower().Split(',').ToList();
				Array myArray3 = Array.CreateInstance(field.FieldType.GetElementType(), arrayEntries.Count);
				int aei = 0;
				foreach (string ae in arrayEntries)
				{
					myArray3.SetValue(Convert.ChangeType(ae, field.FieldType.GetElementType()), aei);
					field.SetValue(t, myArray3);
					wasSet2 = true;
					aei++;
				}
			}
		}
		else if (field.FieldType.IsEnum)
		{
			wasSet2 = SetEnum(t, field, value);
		}
		else
		{
			field.SetValue(t, Convert.ChangeType(value, field.FieldType));
			wasSet2 = true;
		}
		if (wasSet2)
		{
			return;
		}
		throw new ApplicationException("Invalid command line parameter [" + name + "]");
	}

	public static bool SetEnum(object t, FieldInfo field, string value)
	{
		bool wasSet = false;
		IEnumerable<object> source = field.FieldType.GetEnumValues().Cast<object>();
		Func<object, bool> func = default(Func<object, bool>);
		Func<object, bool> func2 = func;
		if (func2 == null)
		{
			func2 = (func = (object ee) => string.Compare(ee.ToString().ToLower(), value.ToLower(), StringComparison.Ordinal) == 0);
		}
		foreach (object ee2 in source.Where(func2))
		{
			field.SetValue(t, Convert.ChangeType(ee2, field.FieldType));
			wasSet = true;
		}
		return wasSet;
	}
}
