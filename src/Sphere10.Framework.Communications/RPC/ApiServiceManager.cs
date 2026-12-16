// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Polyminer
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;

namespace Sphere10.Framework.Communications.RPC;

//Service Manager Singleton
public class ApiServiceManager {
	private static Dictionary<string, ApiService> Services = new Dictionary<string, ApiService>();

	private static readonly SynchronizedObject _mutex = new();

	//Register an object with RpcAPIService attribute.
	//If the object is not an APIService, the manager will create one as a placeholder.
	public static void RegisterService(object service) {
		using (_mutex.EnterWriteScope()) {
			var apiNameAttr = service.GetType().GetCustomAttribute(typeof(RpcAPIServiceAttribute));
			string apiName = apiNameAttr == null ? "" : (apiNameAttr as RpcAPIServiceAttribute).ApiName;
			apiName = apiName.ToLower();

			ApiService api = null;
			Services.TryGetValue(apiName, out api);
			//Only allow anonymous api to "re-register" in orer to add some new RPC methods
			if (api != null && apiName.Length != 0)
				throw new Exception($"RPC service '{apiName}' is allready registered");

			//Handle anon api
			if (api != null)
				api.AddApi(service);
			else {
				//Add new service
				ApiService apiService = service as ApiService;
				if (apiService == null)
					apiService = new ApiServiceProxy { proxy = service };

				apiService.AddApi(service);
				Services.Add(apiName, apiService);
			}
		}
	}

	public static ApiService GetService(string serviceName) {
		using (_mutex.EnterReadScope()) {
			ApiService service;
			if (Services.TryGetValue(serviceName.ToLower(), out service))
				return service;
			else
				return null;
		}
	}

	//handle 'methodname' or 'service.methodname'
	public static ApiService GetServiceFromMethod(string methodName) {
		using (_mutex.EnterReadScope()) {
			string[] sm = methodName.Split('.', 2).Select(x => x.Trim()).ToArray();
			if (sm.Length == 2)
				return GetService(sm[0]);

			//return anonymous api if no apiname provided
			return GetService("");
		}
	}
	//Unregister service by it's name. One service instance for one name.
	public static void UnregisterService(string serviceName) {
		using (_mutex.EnterWriteScope()) {
			foreach (var s in Services) {
				if (s.Key == serviceName.ToLower()) {
					s.Value.RemoveApi(s.Value);
					Services.Remove(s.Key);
					return;
				}
			}
		}
	}
	//Unregister service instance that is potentially inside another service (ex. anonymous RPC methods)
	public static void UnregisterService(object service) {
		using (_mutex.EnterWriteScope()) {
			var toRemove = new List<string>();
			foreach (var s in Services) {
				if (s.Value.RemoveApi(service))
					toRemove.Add(s.Key);
			}
			foreach (var key in toRemove)
				Services.Remove(key);
		}
	}
}

