// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: David Price
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit http://www.opensource.org/licenses/mit-license.php.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace Sphere10.Framework.Communications;

public class ClientWebSocketsDataSource<TItem> : ProtocolChannelDataSource<TItem> {
	public override Task<long> CountAsync => throw new NotImplementedException();

	public InitializeDelegate InitializeItem { get; init; }
	public UpdateDelegate UpdateItem { get; set; }
	public IdDelegate IdItem { get; set; }

	public ClientWebSocketsDataSource(string uri, bool secure, InitializeDelegate initializeItem, UpdateDelegate updateItem, IdDelegate idItem)
		: base(new ClientWebSocketsChannel(uri, secure)) {

		InitializeItem = initializeItem;
		UpdateItem = updateItem;
		IdItem = idItem;

		ProtocolChannel.ReceivedBytes += ProtocolChannel_ReceivedBytes;
	}

	async public void Close() {
		await ProtocolChannel.CloseAsync();
	}

	private void ProtocolChannel_ReceivedBytes(ReadOnlyMemory<byte> message) {
		var returnPacket = new WebSocketsPacket(message.ToArray());

		if (!returnPacket.Tokens.Any()) {
			throw new Exception("1 XXXXXXXXX ClientWebSocketsDataSource received bad packet");
		}

		var totalItems = 0;
		if (!int.TryParse(returnPacket.Tokens[1], out totalItems)) {
			throw new Exception("2 XXXXXXXXX ClientWebSocketsDataSource received bad packet");
		}

		var returnData = JsonConvert.DeserializeObject<List<TItem>>(returnPacket.JsonData);
		var mutatedItems = new DataSourceMutatedItems<TItem>();
		mutatedItems.TotalItems = totalItems; // this is the count of all items, not just the count of the returned items
		switch (returnPacket.Tokens[0]) {

			case WebSocketsDataSourceVerbs.NewReturn:
			case WebSocketsDataSourceVerbs.CreateReturn:
				foreach (var returnItem in returnData) {
					mutatedItems.UpdatedItems.Add(new CrudActionItem<TItem>(CrudAction.Create, returnItem));
				}
				break;

			case WebSocketsDataSourceVerbs.ReadReturn:
			case WebSocketsDataSourceVerbs.RefreshReturn:
				foreach (var returnItem in returnData) {
					mutatedItems.UpdatedItems.Add(new CrudActionItem<TItem>(CrudAction.Read, returnItem));
				}
				break;

			case WebSocketsDataSourceVerbs.UpdateReturn:
			case WebSocketsDataSourceVerbs.ValidateReturn:
				foreach (var returnItem in returnData) {
					mutatedItems.UpdatedItems.Add(new CrudActionItem<TItem>(CrudAction.Update, returnItem));
				}
				break;

			case WebSocketsDataSourceVerbs.DeleteReturn:
				foreach (var returnItem in returnData) {
					mutatedItems.UpdatedItems.Add(new CrudActionItem<TItem>(CrudAction.Delete, returnItem));
				}
				break;

			case WebSocketsDataSourceVerbs.CountReturn:
				// the total items have already been filled in 
				break;

			default:
				break;
		}

		RaiseMutatedItems(mutatedItems);
	}

 public override IEnumerable<TItem> NewRange(int count) {
		throw new NotImplementedException();
	}
    public void NewDelayed(int count) {
		var id = ((ClientWebSocketsChannel)ProtocolChannel).Id;

		var sendPacket = new WebSocketsPacket(id, $"{WebSocketsDataSourceVerbs.New} {count}");
		SendBytes(sendPacket.ToBytes());
	}

 public override Task CreateRangeAsync(IEnumerable<TItem> entities) {
		throw new NotImplementedException();
	}
   public void CreateDelayed(IEnumerable<TItem> entities) {
		throw new NotImplementedException();
	}

  public Task<IEnumerable<TItem>> Read(string searchTerm, int pageLength, ref int page, string sortProperty, SortDirection sortDirection, out int totalItems) {

		var usePage = page;
		var returnData = new List<TItem>();

		var task = Task.Run(async () => {
			// start the blocking
			var tcs = new TaskCompletionSource();

			ProtocolChannel.ReceivedBytes += message => {

				var returnPacket = new WebSocketsPacket(message.ToArray());

				var totalItems = 0;
				if (returnPacket.Tokens.Length != 2 && returnPacket.Tokens[0] != WebSocketsDataSourceVerbs.ReadReturn && !int.TryParse(returnPacket.Tokens[1], out totalItems))
					throw new Exception("ClientWebSocketsDataSource Read() received bad message");

				totalItems = int.Parse(returnPacket.Tokens[1]);

				returnData = JsonConvert.DeserializeObject<List<TItem>>(returnPacket.JsonData);

				var mutatedItems = new DataSourceMutatedItems<TItem>();
				mutatedItems.TotalItems = totalItems;
				foreach (var returnItem in returnData) {
					mutatedItems.UpdatedItems.Add(new CrudActionItem<TItem>(CrudAction.Create, returnItem));
				}
				RaiseMutatedItems(mutatedItems);

				// end the blocking
				tcs.SetResult();
			};

			var id = ((ClientWebSocketsChannel)ProtocolChannel).Id;

			// if the search term has a comma, we're screwed
			var sendPacket = new WebSocketsPacket(id, $"{WebSocketsDataSourceVerbs.Read} {searchTerm} {pageLength} {usePage} {sortProperty} {sortDirection}");
			SendBytes(sendPacket.ToBytes());

			tcs.Task.Wait();

			//await tcs.Task;
			//	totalItems = returnData.Count;

			//		return (IEnumerable<TItem>)returnData;
		});

		task.Wait();

		//totalItems = returnData.Count;
		//return (IEnumerable<TItem>)returnData;

		totalItems = returnData.Count;

		return Task.FromResult((IEnumerable<TItem>)returnData);
	}

 public override Task<DataSourceItems<TItem>> ReadRangeAsync(string searchTerm, int pageLength, int page, string sortProperty, SortDirection sortDirection) {
		throw new NotImplementedException();
	}
   public void ReadDelayed(string searchTerm, int pageLength, int page, string sortProperty, SortDirection sortDirection) {
		var usePage = page;

		var id = ((ClientWebSocketsChannel)ProtocolChannel).Id;

		// if the search term has a comma, we're screwed
		var sendPacket = new WebSocketsPacket(id, $"{WebSocketsDataSourceVerbs.Read} {searchTerm} {pageLength} {usePage} {sortProperty} {sortDirection}");
		SendBytes(sendPacket.ToBytes());
	}

   public override Task RefreshRangeAsync(TItem[] entities) {
		throw new NotImplementedException();
	}
  public void RefreshDelayed(IEnumerable<TItem> entities) {
		var jsonData = JsonConvert.SerializeObject(entities);
		var id = ((ClientWebSocketsChannel)ProtocolChannel).Id;
		var sendPacket = new WebSocketsPacket(id, $"{WebSocketsDataSourceVerbs.Refresh} {entities.Count()}", jsonData);
		SendBytes(sendPacket.ToBytes());
	}

 public override Task UpdateRangeAsync(IEnumerable<TItem> entities) {

		var task = Task.Run(async () => {
			// start the blocking
			var tcs = new TaskCompletionSource();

			ProtocolChannel.ReceivedBytes += message => {
				var returnPacket = new WebSocketsPacket(message.ToArray());
				var totalItems = 0;
				if (returnPacket.Tokens.Length != 2 && returnPacket.Tokens[0] != WebSocketsDataSourceVerbs.UpdateReturn && !int.TryParse(returnPacket.Tokens[1], out totalItems))
					throw new Exception("ClientWebSocketsDataSource New received bad message");

				totalItems = int.Parse(returnPacket.Tokens[1]);

				var mutatedItems = new DataSourceMutatedItems<TItem>();
				mutatedItems.TotalItems = totalItems;

				// don't send the actual items to the Event
				//foreach (var returnItem in returnData) {
				//	mutatedItems.UpdatedItems.Add(new CrudActionItem<TItem>(CrudAction.Create, returnItem));
				//}

				RaiseMutatedItems(mutatedItems);

				// end the blocking
				tcs.SetResult();
			};

			UpdateDelayed(entities);

			await tcs.Task;
		});

		return task;
	}
   public void UpdateDelayed(IEnumerable<TItem> entities) {
		var jsonData = JsonConvert.SerializeObject(entities);
		var id = ((ClientWebSocketsChannel)ProtocolChannel).Id;
		var sendPacket = new WebSocketsPacket(id, $"{WebSocketsDataSourceVerbs.Update} {entities.Count()}", jsonData);
		SendBytes(sendPacket.ToBytes());
	}

 public override Task DeleteRangeAsync(IEnumerable<TItem> entities) {
		throw new NotImplementedException();
	}
   public void DeleteDelayed(IEnumerable<TItem> entities) {
		var jsonData = JsonConvert.SerializeObject(entities);
		var id = ((ClientWebSocketsChannel)ProtocolChannel).Id;
		var sendPacket = new WebSocketsPacket(id, $"{WebSocketsDataSourceVerbs.Delete} {entities.Count()}", jsonData);
		SendBytes(sendPacket.ToBytes());
	}

    public override Task<Result> ValidateRangeAsync(IEnumerable<(TItem entity, CrudAction action)> actions) {
		throw new NotImplementedException();
	}
  public void ValidateDelayed(IEnumerable<(TItem entity, CrudAction action)> actions) {
		throw new NotImplementedException();
	}

	/*		public override IEnumerable<TItem> New(int count) {

				var returnData = new List<TItem>();

				var task = Task.Run(async () => {
					// start the blocking
					var tcs = new TaskCompletionSource();

					ProtocolChannel.ReceivedBytes += message => {
						var returnPacket = new WebSocketsPacket(message.ToArray());
						var totalItems = 0;
						if (returnPacket.Tokens.Length != 2 && returnPacket.Tokens[0] != "newreturn" && !int.TryParse(returnPacket.Tokens[1], out totalItems)) 
							throw new Exception("ClientWebSocketsDataSource New received bad message");

						totalItems = int.Parse(returnPacket.Tokens[1]);

						//if (returnPacket.Message != "newreturn") throw new Exception("ClientWebSocketsDataSource New received bad message");

						returnData = JsonConvert.DeserializeObject<List<TItem>>(returnPacket.JsonData);

						var mutatedItems = new DataSourceMutatedItems<TItem>();
						mutatedItems.TotalItems = totalItems;

						// don't send the actual items to the Event 
						//foreach (var returnItem in returnData) {
						//	mutatedItems.UpdatedItems.Add(new CrudActionItem<TItem>(CrudAction.Create, returnItem));
						//}

						MutatedItems.Invoke(mutatedItems);

						// end the blocking
						tcs.SetResult();
					};

					var sendPacket = new WebSocketsPacket($"new {count}");
					SendBytes(sendPacket.ToBytes());

					await tcs.Task;
				});

				task.Wait();

				return returnData;
			}
	*/
	/*
					private void ProtocolChannel_ReceivedNewBytes(ReadOnlyMemory<byte> message) {
						var returnPacket = new WebSocketsPacket(message.ToArray());
						var totalItems = 0;
						if (returnPacket.Tokens.Length != 2 && returnPacket.Tokens[0] != "newreturn" && !int.TryParse(returnPacket.Tokens[1], out totalItems))
							throw new Exception("ClientWebSocketsDataSource New received bad message");

						totalItems = int.Parse(returnPacket.Tokens[1]);

						var returnData = JsonConvert.DeserializeObject<List<TItem>>(returnPacket.JsonData);

						var mutatedItems = new DataSourceMutatedItems<TItem>();
						mutatedItems.TotalItems = totalItems;

						// don't send the actual items to the Event 
						//foreach (var returnItem in returnData) {
						//	mutatedItems.UpdatedItems.Add(new CrudActionItem<TItem>(CrudAction.Create, returnItem));
						//}

						MutatedItems.Invoke(mutatedItems);

						ProtocolChannel.ReceivedBytes -= ProtocolChannel_ReceivedNewBytes;
					}
			*/
	/*
			private void ProtocolChannel_ReceivedReadSyncBytes(ReadOnlyMemory<byte> message) {
				var returnPacket = new WebSocketsPacket(message.ToArray());

				var totalItems = 0;
				if (returnPacket.Tokens.Length != 2 && returnPacket.Tokens[0] != "readreturn" && !int.TryParse(returnPacket.Tokens[1], out totalItems))
					throw new Exception("ClientWebSocketsDataSource Read() received bad message");

				totalItems = int.Parse(returnPacket.Tokens[1]);

				var mutatedItems = new DataSourceMutatedItems<TItem>();
				var returnData = JsonConvert.DeserializeObject<List<TItem>>(returnPacket.JsonData);
				mutatedItems.TotalItems = totalItems;
				foreach (var returnItem in returnData) {
					mutatedItems.UpdatedItems.Add(new CrudActionItem<TItem>(CrudAction.Create, returnItem));
				}

				MutatedItems.Invoke(mutatedItems);
				ProtocolChannel.ReceivedBytes -= ProtocolChannel_ReceivedReadSyncBytes;
			}
	*/
	/*
			public override Task Update(IEnumerable<TItem> entities) {

				var task = Task.Run(async () => {
					// start the blocking
					var tcs = new TaskCompletionSource();

					ProtocolChannel.ReceivedBytes += message => {
						var returnPacket = new WebSocketsPacket(message.ToArray());
						var totalItems = 0;
						if (returnPacket.Tokens.Length != 2 && returnPacket.Tokens[0] != "newreturn" && !int.TryParse(returnPacket.Tokens[1], out totalItems))
							throw new Exception("ClientWebSocketsDataSource New received bad message");

						totalItems = int.Parse(returnPacket.Tokens[1]);

						//if (returnPacket.Message != "newreturn") throw new Exception("ClientWebSocketsDataSource New received bad message");

						returnData = JsonConvert.DeserializeObject<List<TItem>>(returnPacket.JsonData);

						var mutatedItems = new DataSourceMutatedItems<TItem>();
						mutatedItems.TotalItems = totalItems;

						// don't send the actual items to the Event 
						//foreach (var returnItem in returnData) {
						//	mutatedItems.UpdatedItems.Add(new CrudActionItem<TItem>(CrudAction.Create, returnItem));
						//}

						MutatedItems.Invoke(mutatedItems);

						// end the blocking
						tcs.SetResult();
					};

					var sendPacket = new WebSocketsPacket($"new {count}");
					SendBytes(sendPacket.ToBytes());

					await tcs.Task;
				});

				task.Wait();

	//			throw new NotImplementedException();
			}
	*/

   public void CountDelayed() {
		throw new NotImplementedException();
	}
}

