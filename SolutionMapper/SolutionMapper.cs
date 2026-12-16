using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

using System.Collections.Concurrent;

namespace Solution.SolutionMapper;

/// <summary>
/// Gestisce la configurazione e l'esecuzione delle regole di mapping tra tipi.
/// Permette di aggiungere profili, regole di mapping e converter personalizzati.
/// </summary>
public class SolutionMapper
{
	// Dizionario thread-safe O(1) delle regole di mapping (profili e mapping espliciti)
	private readonly ConcurrentDictionary<(Type, Type), object> _rules = new();
	private readonly ConcurrentDictionary<object, Delegate> _compiledExpressions = new();

	// Dizionario thread-safe di converter tra tipi specifici
	private readonly ConcurrentDictionary<(Type, Type), object> _typeConverters = new();

	// Cache reflection per coppie di proprietà, metodi Map generici e metodi Convert dei converter
	private static readonly ConcurrentDictionary<(Type, Type), (PropertyInfo Src, PropertyInfo Dest)[]> _propertyPairsCache = new();
	private static readonly MethodInfo _mapGenericMethodDef = typeof(SolutionMapper)
		.GetMethods()
		.First(m => m.Name == "Map" && m.IsGenericMethodDefinition && m.GetParameters().Length == 2);
	private static readonly ConcurrentDictionary<(Type, Type), MethodInfo> _mapMethodCache = new();
	private static readonly ConcurrentDictionary<Type, MethodInfo?> _converterMethodCache = new();

	private static (PropertyInfo Src, PropertyInfo Dest)[] GetPropertyPairs(Type srcType, Type destType)
	{
		return _propertyPairsCache.GetOrAdd((srcType, destType), static key =>
		{
			var srcMap = key.Item1
				.GetProperties(BindingFlags.Public | BindingFlags.Instance)
				.GroupBy(p => p.Name)
				.ToDictionary(g => g.Key, g => g.First());

			var destProps = key.Item2.GetProperties(BindingFlags.Public | BindingFlags.Instance);
			var pairs = new List<(PropertyInfo Src, PropertyInfo Dest)>(destProps.Length);
			foreach (var dp in destProps)
			{
				if (srcMap.TryGetValue(dp.Name, out var sp))
					pairs.Add((sp, dp));
			}
			return pairs.ToArray();
		});
	}

	private static MethodInfo? GetConvertMethod(Type converterType)
	{
		return _converterMethodCache.GetOrAdd(converterType, static t =>
		{
			var methods = t.GetMethods(BindingFlags.Public | BindingFlags.Instance)
				.Where(m => m.Name == "Convert")
				.ToArray();
			return methods.FirstOrDefault(m => m.GetParameters().Length == 3)
				?? methods.FirstOrDefault(m => m.GetParameters().Length == 2)
				?? methods.FirstOrDefault();
		});
	}

	private static object? InvokeConverter(object converter, object? value, object? destValue, ResolutionContext context)
	{
		var method = GetConvertMethod(converter.GetType());
		if (method == null)
			return value;
		return method.GetParameters().Length == 2
			? method.Invoke(converter, new[] { value, context })
			: method.Invoke(converter, new[] { value, destValue, context });
	}

	private void RegisterRuleObject(object rule)
	{
		var ruleType = rule.GetType();
		if (ruleType.IsGenericType)
		{
			var args = ruleType.GetGenericArguments();
			if (args.Length == 2)
				_rules.TryAdd((args[0], args[1]), rule);
		}
	}

	/// <summary>
	/// Aggiunge un profilo di mapping, includendo tutte le regole definite nel profilo.
	/// </summary>
	public void AddProfile(SolutionMapperProfile profile)
	{
		foreach (var rule in profile.Rules)
			RegisterRuleObject(rule);
	}

	/// <summary>
	/// Aggiunge una regola di mapping esplicita tra TSource e TDest.
	/// </summary>
	public void AddMapping<TSource, TDest>(SolutionMappingExpression<TSource, TDest> mapping)
	{
		_rules.TryAdd((typeof(TSource), typeof(TDest)), mapping);
	}

	/// <summary>
	/// Aggiunge un converter personalizzato tra TSource e TDest.
	/// </summary>
	public void AddTypeConverter<TSource, TDest>(ITypeConverter<TSource, TDest> converter)
	{
		_typeConverters[(typeof(TSource), typeof(TDest))] = converter;
	}

	/// <summary>
	/// Esegue il mapping da TSource a TDest, creando un nuovo contesto di risoluzione.
	/// </summary>
	public TDest Map<TSource, TDest>(TSource source) where TDest : new()
	{
		return Map<TSource, TDest>(source, new ResolutionContext());
	}

	/// <summary>
	/// Esegue il mapping da TSource a TDest usando il contesto specificato.
	/// </summary>
	public TDest Map<TSource, TDest>(TSource source, ResolutionContext context)
		where TDest : new()
	{
		if (source == null)
			return default!;

		context ??= new ResolutionContext();

		// Protezione cicli e profondità massima (previene StackOverflowException)
		if (context.InstanceCache.TryGetValue(source, out var cached) && cached is TDest cachedDest)
			return cachedDest;

		// Check if we're mapping collections - integrato all'inizio per gestire liste direttamente
		if (IsListType(typeof(TSource)) && IsListType(typeof(TDest)))
		{
			return MapCollection<TSource, TDest>(source, context);
		}

		// Cerca la regola di mapping appropriata O(1) lock-free
		_rules.TryGetValue((typeof(TSource), typeof(TDest)), out var ruleObj);
		var rule = ruleObj as SolutionMappingExpression<TSource, TDest>;
		if (rule == null)
		{
			throw new InvalidOperationException(
				$"Mapping rule not found for {typeof(TSource).Name} → {typeof(TDest).Name}. " +
				$"Configura CreateMap<{typeof(TSource).Name}, {typeof(TDest).Name}> o usa ReverseMap nel profilo."
			);
		}

		int effectiveMaxDepth = rule.MaxDepthValue ?? context.MaxDepth;
		if (effectiveMaxDepth > 0 && context.CurrentDepth >= effectiveMaxDepth)
			return default!;

		TDest dest;

		// Costruzione dell'oggetto di destinazione tramite costruttori personalizzati se presenti
		if (rule.CustomCtor != null)
			dest = rule.CustomCtor(source);
		else if (rule.CustomCtorWithContext != null)
			dest = rule.CustomCtorWithContext(source, context);
		else
			dest = new TDest();

		// Registra subito l'istanza nella cache per gestire riferimenti ciclici
		if (!typeof(TSource).IsValueType)
			context.InstanceCache[source] = dest!;

		context.CurrentDepth++;
		try
		{
			// Azioni da eseguire prima del mapping
			rule.BeforeMapAction?.Invoke(source, dest);
			rule.BeforeMapActionWithContext?.Invoke(source, dest, context);

			// Se è definito un converter o una funzione di mapping personalizzata, la si usa
			if (rule.TypeConverter != null)
				return rule.TypeConverter.Convert(source, dest, context);
			if (rule.CustomMappingFunction != null)
				return rule.CustomMappingFunction(source, dest, context);
			if (rule.CustomMappingExpression != null)
			{
				var compiled = (Func<TSource, TDest>)_compiledExpressions.GetOrAdd(rule, _ => rule.CustomMappingExpression.Compile());
				return compiled(source);
			}

			bool IsIgnored(string propName) =>
				rule.IgnoredMembers.Contains(propName) ||
				(context.Items.TryGetValue("IgnoreProps", out var ignoreObj) &&
				 ignoreObj is HashSet<string> ignoreSet &&
				 ignoreSet.Contains(propName));

			bool IsSetterAllowed(PropertyInfo prop) =>
				prop.CanWrite && (!rule.IgnoreInaccessibleSetter || (prop.SetMethod != null && prop.SetMethod.IsPublic));

			// Se sono definiti membri tramite ForMember, si mappano esplicitamente
			if (rule.Members.Count > 0)
			{
				// Mappa le proprietà definite con ForMember
				foreach (var (destProp, getter, valueConverter) in rule.Members)
				{
					if (IsIgnored(destProp.Name) || !IsSetterAllowed(destProp)) continue;
					var value = getter(source);

					if (valueConverter != null)
					{
						// Usa il converter specifico per il membro
						object? currentDestVal = destProp.CanRead ? destProp.GetValue(dest) : null;
						value = InvokeConverter(valueConverter, value, currentDestVal, context);
					}
					else
					{
						// Gestione di tipi complessi e conversioni generiche, inclusi liste
						var srcType = value?.GetType();
						var destType = destProp.PropertyType;
						if (srcType != null && (IsComplexType(srcType) || IsListType(srcType)) &&
							(IsComplexType(destType) || IsListType(destType)) &&
							HasMappingRule(srcType, destType))
						{
							value = MapDynamic(value, destType, context);
						}
						else
						{
							object? currentDestVal = destProp.CanRead ? destProp.GetValue(dest) : null;
							value = ConvertWithTypeConverter(value, currentDestVal, destType, context);
						}
					}

					destProp.SetValue(dest, value);
				}

				// Mappa automaticamente le proprietà non gestite da ForMember e non ignorate (cache O(1))
				var mappedNames = new HashSet<string>(rule.Members.Count);
				foreach (var m in rule.Members)
					mappedNames.Add(m.destProp.Name);

				foreach (var (srcProp, destProp) in GetPropertyPairs(typeof(TSource), typeof(TDest)))
				{
					if (mappedNames.Contains(destProp.Name)) continue;
					if (IsIgnored(destProp.Name)) continue;

					if (IsSetterAllowed(destProp))
					{
						object? value = null;
						try
						{
							if (srcProp.GetMethod == null || !srcProp.GetMethod.IsPublic)
								throw new InvalidOperationException($"La proprietà '{srcProp.Name}' di '{srcProp.DeclaringType?.Name}' non ha un getter pubblico.");

							value = srcProp.GetValue(source);
						}
						catch (Exception ex)
						{
							throw new InvalidOperationException(
								$"Errore nel mapping: impossibile ottenere il valore per la proprietà '{srcProp.Name}' " +
								$"({srcProp.DeclaringType?.Name}). " +
								$"Verifica che la proprietà abbia un getter pubblico e che la configurazione del mapping sia corretta. " +
								$"Dettaglio: {ex.Message}", ex);
						}

						// Mapping ricorsivo per tipi complessi o liste
						var srcType = value?.GetType();
						var destType = destProp.PropertyType;
						if (value != null && (IsComplexType(srcType!) || IsListType(srcType!)) &&
							(IsComplexType(destType) || IsListType(destType)) &&
							HasMappingRule(srcType!, destType))
						{
							value = MapDynamic(value, destType, context);
						}
						else
						{
							object? currentDestVal = destProp.CanRead ? destProp.GetValue(dest) : null;
							value = ConvertWithTypeConverter(value, currentDestVal, destType, context);
						}

						destProp.SetValue(dest, value);
					}
				}
			}
			else
			{
				// Mappatura automatica classica: proprietà con lo stesso nome e tipo (cache O(1))
				foreach (var (srcProp, destProp) in GetPropertyPairs(typeof(TSource), typeof(TDest)))
				{
					if (IsIgnored(destProp.Name)) continue;
					if (IsSetterAllowed(destProp) && srcProp.CanRead)
					{
						var value = srcProp.GetValue(source);

						// Se il tipo è complesso o lista e c'è una regola di mapping, usa Map ricorsivo
						var srcType = value?.GetType();
						var destType = destProp.PropertyType;
						if (value != null && (IsComplexType(srcType!) || IsListType(srcType!)) &&
							(IsComplexType(destType) || IsListType(destType)) &&
							HasMappingRule(srcType!, destType))
						{
							// Se la destinazione è una collezione interfaccia, crea una List<T> e assegna quella
							if (IsListType(destType) && destType.IsInterface)
							{
								var destElementType = GetElementType(destType);
								var listType = typeof(List<>).MakeGenericType(destElementType);
								value = MapDynamic(value, listType, context);
							}
							else
							{
								value = MapDynamic(value, destType, context);
							}
						}
						else
						{
							object? currentDestVal = destProp.CanRead ? destProp.GetValue(dest) : null;
							value = ConvertWithTypeConverter(value, currentDestVal, destType, context);
						}

						destProp.SetValue(dest, value);
					}
				}
			}

			// Azioni da eseguire dopo il mapping
			rule.AfterMapAction?.Invoke(source, dest);
			rule.AfterMapActionWithContext?.Invoke(source, dest, context);

			return dest;
		}
		finally
		{
			context.CurrentDepth--;
		}
	}

	/// <summary>
	/// Maps collections (List, IList, ICollection, IEnumerable) element by element.
	/// </summary>
	private TDest MapCollection<TSource, TDest>(TSource sourceCollection, ResolutionContext context)
		where TDest : new()
	{
		if (sourceCollection == null)
			return default(TDest);

		var sourceType = typeof(TSource);
		var destType = typeof(TDest);

		// Get element types
		var sourceElementType = GetElementType(sourceType);
		var destElementType = GetElementType(destType);

		if (sourceElementType == null || destElementType == null)
			throw new InvalidOperationException($"Cannot determine element types for {sourceType.Name} → {destType.Name}");

		// Check if we have a mapping rule for the element types
		if (!HasMappingRule(sourceElementType, destElementType))
			throw new InvalidOperationException($"No mapping rule found for element types {sourceElementType.Name} → {destElementType.Name}");

		// Convert source to IEnumerable
		var sourceEnumerable = sourceCollection as System.Collections.IEnumerable;
		if (sourceEnumerable == null)
			throw new InvalidOperationException($"Source collection {sourceType.Name} is not IEnumerable");

		// Create destination list
		var destListType = typeof(List<>).MakeGenericType(destElementType);
		var destList = Activator.CreateInstance(destListType) as System.Collections.IList;

		// Map each element
		foreach (var sourceItem in sourceEnumerable)
		{
			if (sourceItem == null)
			{
				destList.Add(null);
				continue;
			}

			var destItem = MapDynamic(sourceItem, destElementType, context);
			destList.Add(destItem);
		}

		// Se il tipo destinazione è una delle principali interfacce collezione, restituisci direttamente la List<T>
		if (destType.IsGenericType)
		{
			var destGenDef = destType.GetGenericTypeDefinition();
			if (destGenDef == typeof(IEnumerable<>) || destGenDef == typeof(IList<>) || destGenDef == typeof(ICollection<>))
			{
				return (TDest)destList;
			}
		}

		// Se il tipo destinazione è List<T> o compatibile, restituisci la lista
		if (destType.IsGenericType && destType.GetGenericTypeDefinition() == typeof(List<>))
		{
			return (TDest)destList;
		}

		if (destType.IsAssignableFrom(destListType))
		{
			return (TDest)destList;
		}

		// Prova a creare un'istanza di TDest e popolarla
		var destInstance = new TDest();
		if (destInstance is System.Collections.IList destInstanceList)
		{
			foreach (var item in destList)
			{
				destInstanceList.Add(item);
			}
			return destInstance;
		}

		throw new InvalidOperationException($"Cannot create or populate destination collection of type {destType.Name}");
	}

	/// <summary>
	/// Checks if a type is a List or other collection type.
	/// </summary>
	private bool IsListType(Type type)
	{
		if (type == null) return false;

		return type.IsGenericType &&
			   (type.GetGenericTypeDefinition() == typeof(List<>) ||
				type.GetGenericTypeDefinition() == typeof(IList<>) ||
				type.GetGenericTypeDefinition() == typeof(ICollection<>) ||
				type.GetGenericTypeDefinition() == typeof(IEnumerable<>));
	}

	/// <summary>
	/// Gets the element type of a collection type.
	/// </summary>
	private Type GetElementType(Type collectionType)
	{
		if (collectionType.IsGenericType)
		{
			var genericArgs = collectionType.GetGenericArguments();
			if (genericArgs.Length == 1)
				return genericArgs[0];
		}
		return null;
	}

	/// <summary>
	/// Prova a convertire il valore usando un converter registrato, oppure usa la conversione di tipo standard.
	/// </summary>
	private object? ConvertWithTypeConverter(object? value, object? destination, Type destType, ResolutionContext context)
	{
		if (value == null) return null;
		var srcType = value.GetType();
		if (srcType == destType || destType.IsAssignableFrom(srcType))
			return value;

		if (_typeConverters.TryGetValue((srcType, destType), out var converterObj))
		{
			return InvokeConverter(converterObj, value, destination, context);
		}
		try
		{
			Type targetType = Nullable.GetUnderlyingType(destType) ?? destType;
			if (targetType.IsEnum)
				return value is string s ? Enum.Parse(targetType, s, ignoreCase: true) : Enum.ToObject(targetType, value);
			return Convert.ChangeType(value, targetType);
		}
		catch
		{
			return null;
		}
	}

	/// <summary>
	/// Determina se il tipo è una classe complessa (escludendo le stringhe).
	/// </summary>
	private bool IsComplexType(Type type)
	{
		return type.IsClass && type != typeof(string);
	}

	/// <summary>
	/// Verifica se esiste una regola di mapping tra i due tipi, includendo il supporto per le collezioni generiche.
	/// </summary>
	private bool HasMappingRule(Type srcType, Type destType)
	{
		if (_rules.ContainsKey((srcType, destType)))
			return true;

		// Check collection mapping rule - per le liste, controlla se esistono regole per gli elementi
		if (IsListType(srcType) && IsListType(destType))
		{
			var srcElementType = GetElementType(srcType);
			var destElementType = GetElementType(destType);

			if (srcElementType != null && destElementType != null)
			{
				return HasMappingRule(srcElementType, destElementType);
			}
		}

		return false;
	}

	/// <summary>
	/// Esegue il mapping dinamico tra oggetti di tipo sconosciuto a tempo di compilazione.
	/// </summary>
	public object MapDynamic(object source, Type destType)
	{
		return MapDynamic(source, destType, new ResolutionContext());
	}

	private object MapDynamic(object source, Type destType, ResolutionContext context)
	{
		var srcType = source.GetType();
		// Crea una regola di mapping T -> T se i tipi coincidono (O(1) thread-safe)
		if (srcType == destType && !_rules.ContainsKey((srcType, destType)))
		{
			var mappingType = typeof(SolutionMappingExpression<,>).MakeGenericType(srcType, destType);
			var mapping = Activator.CreateInstance(mappingType);
			if (mapping != null)
				_rules.TryAdd((srcType, destType), mapping);
		}

		var genericMethod = _mapMethodCache.GetOrAdd((srcType, destType), static key =>
			_mapGenericMethodDef.MakeGenericMethod(key.Item1, key.Item2));
		return genericMethod.Invoke(this, new[] { source, context })!;
	}
}
