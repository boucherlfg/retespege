using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Frigga.Editor
{
	/// <summary>
	/// The UIToolkit team broke the core API "ShowObjectPicker", implemented their own version, and then made it 'internal'
	/// to prevent anyone else from using the code.
	///
	/// ***NOTE: Unity has TWO DIFFERENT INCOMPATIBLE CLASSES that both have the name "UnityEditor.ObjectSelector", and you
	/// can find yourself accessing different classes at Editor time. ***
	///
	/// Usage:
	/// e.g. to pick a Material:
	///    ((Material)null).ShowObjectPicker<Material>( o => { Debug.Log( "selector closed"+o.name ); }, o => { Debug.Log( "selector updated"+o.name ); } );
	///
	/// (or you can directly access the static method using the full class name here)
	/// </summary>
	/// <remarks>
	/// The internal signature we call is:
	/// Show(Object obj, Type requiredType, Object objectBeingEdited, bool allowSceneObjects, List&lt;...&gt; allowedIds,
	///      Action&lt;Object&gt; onClosed, Action&lt;Object&gt; onUpdated, bool showNoneItem, ...optional parameters)
	///
	/// Unity keeps changing the tail of this signature, so the method is matched by its stable leading parameters only:
	/// - 2022.3: 8 parameters, allowed ids are List&lt;int&gt;
	/// - 6000.4: allowed ids became List&lt;EntityId&gt;
	/// - 6000.5: added "bool allowBuiltinResources = true"
	/// - 6000.6: added "bool excludeSceneAssets = false"
	/// Any additional trailing parameters are filled with their default values.
	/// </remarks>
	public static class WorkaroundUnityUIToolkitBrokenObjectSelector
	{
		public enum ObjectPickerSources
		{
			ASSETS,
			ASSETS_AND_SCENE,
			MONOBEHAVIOURS,
		}

		private const int KnownParameterCount = 8;

		private static MethodInfo _showMethod;

		public static void ShowObjectPicker<T>( this T initialValue, Action<T> OnSelectorClosed, Action<T> OnSelectionChanged, ObjectPickerSources sources = ObjectPickerSources.ASSETS ) where T : UnityEngine.Object
		{
			ShowObjectPicker<T>( OnSelectorClosed, OnSelectionChanged, initialValue, sources );
		}

		private static Type GetObjectSelectorType()
		{
			return typeof(UnityEditor.Editor).Assembly.GetType( "UnityEditor.ObjectSelector" );
		}

		private static MethodInfo _InternalFetchMethod__ObjectSelector_Show()
		{
			if( _showMethod != null )
			{
				return _showMethod;
			}

			var hiddenType = GetObjectSelectorType();
			const string methodName = "Show";

			_showMethod = hiddenType
				.GetMethods( BindingFlags.NonPublic | BindingFlags.Instance )
				.Where( info => info.Name == methodName )
				.FirstOrDefault( info =>
				{
					var parameters = info.GetParameters();
					return parameters.Length >= KnownParameterCount
					       && parameters[0].ParameterType == typeof(Object)
					       && parameters[1].ParameterType == typeof(Type)
					       && parameters[2].ParameterType == typeof(Object)
					       && parameters[3].ParameterType == typeof(bool)
					       && parameters[4].ParameterType.IsGenericType
					       && parameters[4].ParameterType.GetGenericTypeDefinition() == typeof(System.Collections.Generic.List<>)
					       && parameters[5].ParameterType == typeof(Action<Object>)
					       && parameters[6].ParameterType == typeof(Action<Object>)
					       && parameters[7].ParameterType == typeof(bool)
					       && parameters.Skip( KnownParameterCount ).All( x => x.HasDefaultValue );
				} );

			if( _showMethod == null )
			{
				Debug.LogError( "Frigga: Unity changed the internal ObjectSelector API. Found \"" + methodName + "\" methods: \n" + string.Join( ",\n", hiddenType.GetMethods( BindingFlags.NonPublic | BindingFlags.Instance )
					.Where( info => info.Name == methodName ).Select( info => "  " + info.Name + " {" + string.Join( ",\n      ", info.GetParameters().Select( parameterInfo => parameterInfo.Name + ":" + parameterInfo.ParameterType ) ) + "\n}\n" ) ) );
			}

			return _showMethod;
		}

		private static void InvokeShow( Object initialValueOrNull, Type type, bool allowSceneObjects, Action<Object> onSelectorClosed, Action<Object> onSelectedUpdated )
		{
			var miShow = _InternalFetchMethod__ObjectSelector_Show();
			if( miShow == null )
			{
				return;
			}

			var parameters = miShow.GetParameters();
			var args = new object[parameters.Length];
			args[0] = initialValueOrNull;
			args[1] = type;
			args[2] = null; // objectBeingEdited
			args[3] = allowSceneObjects;
			args[4] = null; // allowed ids (List<int> or List<EntityId> depending on the Unity version)
			args[5] = onSelectorClosed;
			args[6] = onSelectedUpdated;
			args[7] = true; // showNoneItem
			for( var i = KnownParameterCount; i < parameters.Length; i++ )
			{
				var parameterType = parameters[i].ParameterType;
				var defaultValue = parameters[i].DefaultValue;
				// Reflection returns default values of enum parameters as their underlying integer type
				args[i] = parameterType.IsEnum && defaultValue != null
					? Enum.ToObject( parameterType, defaultValue )
					: defaultValue;
			}

			PropertyInfo piGet = GetObjectSelectorType().GetProperty( "get", BindingFlags.Public | BindingFlags.Static );
			if( piGet == null )
			{
				Debug.LogError( "Frigga: Unity changed the internal ObjectSelector API. The \"get\" property was not found." );
				return;
			}
			var os = piGet.GetValue( null );
			miShow.Invoke( os, args );
		}

		public static void ShowObjectPicker<T>( Action<T> OnSelectorClosed, Action<T> OnSelectionChanged, T initialValueOrNull = null, ObjectPickerSources sources = ObjectPickerSources.ASSETS ) where T : UnityEngine.Object
		{
			Action<UnityEngine.Object> onSelectorClosed;
			Action<UnityEngine.Object> onSelectedUpdated;
			switch( sources )
			{
				case ObjectPickerSources.ASSETS:
				case ObjectPickerSources.ASSETS_AND_SCENE:
					onSelectedUpdated = o => { OnSelectionChanged( o as T ); };
					onSelectorClosed = o => OnSelectorClosed.Invoke( o as T );
					break;
				case ObjectPickerSources.MONOBEHAVIOURS:
					onSelectedUpdated = o => OnSelectionChanged( (o as GameObject).GetComponent<T>() );
					onSelectorClosed = o => OnSelectorClosed.Invoke( (o as GameObject).GetComponent<T>() );
					break;
				default:
					throw new Exception( "Impossible value of sources parameter" );
			}

			InvokeShow(
				initialValueOrNull,
				typeof(T),
				(sources == ObjectPickerSources.ASSETS_AND_SCENE) || (sources == ObjectPickerSources.MONOBEHAVIOURS),
				onSelectorClosed,
				onSelectedUpdated
			);
		}

		public static void ShowObjectPicker( Type type, Action<Object> OnSelectorClosed, Action<Object> OnSelectionChanged, Object initialValueOrNull = null, ObjectPickerSources sources = ObjectPickerSources.ASSETS )
		{
			Action<UnityEngine.Object> onSelectorClosed;
			Action<UnityEngine.Object> onSelectedUpdated;
			switch( sources )
			{
				case ObjectPickerSources.ASSETS:
				case ObjectPickerSources.ASSETS_AND_SCENE:
					onSelectedUpdated = o => { OnSelectionChanged( o ); };
					onSelectorClosed = o => OnSelectorClosed.Invoke( o );
					break;
				case ObjectPickerSources.MONOBEHAVIOURS:
					onSelectedUpdated = o => OnSelectionChanged( (o as GameObject).GetComponent( type ) );
					onSelectorClosed = o => OnSelectorClosed.Invoke( (o as GameObject).GetComponent( type ) );
					break;
				default:
					throw new Exception( "Impossible value of sources parameter" );
			}

			InvokeShow(
				initialValueOrNull,
				type,
				(sources == ObjectPickerSources.ASSETS_AND_SCENE) || (sources == ObjectPickerSources.MONOBEHAVIOURS),
				onSelectorClosed,
				onSelectedUpdated
			);
		}

	}
}
