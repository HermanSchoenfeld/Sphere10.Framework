// Copyright (c) Herman Schoenfeld 2018 - Present. All rights reserved. (https://sphere10.com)
// Author: Herman Schoenfeld
//
// Distributed under the MIT software license, see the accompanying file
// LICENSE or visit https://opensource.org/license/mit.
//
// This notice must not be removed when duplicating this file or its contents, in whole or in part.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;

namespace Sphere10.Framework.Communications.Tests;

/// <summary>The keep-newest PCAPNG file: a capture that fits is kept whole, one that outgrows the file keeps its newest packets in order, and
/// each part is a whole file while the capture runs. Each packet's first four bytes are its number.</summary>
[TestFixture]
[Parallelizable(ParallelScope.Children)]
[FixtureLifeCycle(LifeCycle.InstancePerTestCase)]
public class BoundedPcapngFileTests {
	private const int PacketBytes = 1000;
	private string _directory;

	[SetUp]
	public void CreateDirectory() => _directory = Tools.FileSystem.GetTempEmptyDirectory();

	[TearDown]
	public void DeleteDirectory() => Tools.FileSystem.DeleteDirectory(_directory);

	[Test]
	public async Task ACaptureSmallerThanItsMaximumIsKeptWhole() {
		// Fifty packets of about a kilobyte fit a file of one mebibyte
		var path = Path.Combine(_directory, "capture.pcapng");
		await using (var file = await BoundedPcapngFile.CreateAsync(path, BoundedPcapngFile.MinimumBytes, "Tests")) {
			for (var number = 0; number < 50; number++)
				await WriteAsync(file, number);
			await file.CompleteAsync();
			Assert.That((file.PacketsWritten, file.PacketsOverwritten, file.FilePath), Is.EqualTo((50L, 0L, path)));
		}
		Assert.That(await ReadNumbersAsync(path), Is.EqualTo(Enumerable.Range(0, 50)));
		Assert.That(Directory.GetFiles(_directory), Is.EqualTo(new[] { path }));
	}

	[Test]
	public async Task ACaptureLargerThanItsMaximumKeepsTheNewestPacketsWithinTheMaximum() {
		// About three mebibytes go into a file that may hold one
		const int Packets = 3000;
		var path = Path.Combine(_directory, "capture.pcapng");
		long written, overwritten;
		await using (var file = await BoundedPcapngFile.CreateAsync(path, BoundedPcapngFile.MinimumBytes)) {
			for (var number = 0; number < Packets; number++)
				await WriteAsync(file, number);
			await file.CompleteAsync();
			(written, overwritten) = (file.PacketsWritten, file.PacketsOverwritten);
		}

		// The joined file holds the newest packets, in order, without a gap, and at least half the maximum
		var length = new FileInfo(path).Length;
		var numbers = await ReadNumbersAsync(path);
		Assert.That(length, Is.InRange(BoundedPcapngFile.MinimumBytes / 2, BoundedPcapngFile.MinimumBytes));
		Assert.That((written, numbers.Count), Is.EqualTo((Packets, (int)(written - overwritten))));
		Assert.That(numbers, Is.EqualTo(Enumerable.Range(Packets - numbers.Count, numbers.Count)));
		Assert.That(Directory.GetFiles(_directory), Is.EqualTo(new[] { path }), "The two parts were joined into the one file.");
	}

	[Test]
	public async Task WhileTheCaptureRunsEachPartIsAWholeFileThatDescribesItsInterfacesAfresh() {
		// Seven hundred packets are more than half of a mebibyte, so the first part is full
		var path = Path.Combine(_directory, "capture.pcapng");
		await using var file = await BoundedPcapngFile.CreateAsync(path, BoundedPcapngFile.MinimumBytes);
		for (var number = 0; number < 700; number++)
			await WriteAsync(file, number);
		await file.FlushAsync();
		Assert.That(File.Exists(file.OlderPartPath), Is.True);
		Assert.That(file.OlderPartPath, Is.EqualTo(path + BoundedPcapngFile.OlderPartEnding));

		// Each part reads as a file of its own with its interface, and together they are the capture so far
		var older = await ReadPacketsAsync(file.OlderPartPath);
		var newer = await ReadPacketsAsync(path);
		Assert.That(older.Concat(newer).Select(Number), Is.EqualTo(Enumerable.Range(0, 700)));
		foreach (var part in new[] { older, newer })
			Assert.That(part.Select(packet => (packet.Interface.LinkType, packet.Interface.Name, packet.Interface.Description)),
				Is.All.EqualTo(((ushort)1, "Ethernet", Description(Number(part[0])))), "Each part describes the interface with its own first packet's description.");
	}

	[Test]
	public async Task AFileThatNeverTookAPacketCanBeDeletedAndTakesNoMoreAfterwards() {
		var path = Path.Combine(_directory, "capture.pcapng");
		var file = await BoundedPcapngFile.CreateAsync(path, BoundedPcapngFile.MinimumBytes);
		Assert.That(File.Exists(path), Is.True, "The file exists once it is created.");
		await file.DeleteAsync();
		Assert.That(Directory.GetFiles(_directory), Is.Empty);
		await Assert.ThatAsync(() => WriteAsync(file, 1), Throws.TypeOf<InvalidOperationException>(), "A closed file takes no more packets.");
	}

	[Test]
	public async Task AnExistingFileIsNotOverwrittenAndTheMaximumHasAFloor() {
		var path = Path.Combine(_directory, "capture.pcapng");
		await File.WriteAllBytesAsync(path, new byte[] { 1, 2, 3 });
		await Assert.ThatAsync(() => BoundedPcapngFile.CreateAsync(path, BoundedPcapngFile.MinimumBytes), Throws.InstanceOf<IOException>());
		Assert.That(await File.ReadAllBytesAsync(path), Is.EqualTo(new byte[] { 1, 2, 3 }));
		Assert.That(() => BoundedPcapngFile.CreateAsync(Path.Combine(_directory, "small.pcapng"), BoundedPcapngFile.MinimumBytes - 1), Throws.InstanceOf<ArgumentException>());
	}

	// Writes a packet whose first four bytes are its number, under one interface whose description alternates with the number.
	private static Task WriteAsync(BoundedPcapngFile file, int number) {
		var data = new byte[PacketBytes];
		EndianBitConverter.Big.GetBytes(number).CopyTo(data, 0);
		return file.WritePacketAsync((ushort)NetworkLinkType.Ethernet, "Ethernet", Description(number), DateTime.UnixEpoch, data, PacketBytes);
	}

	private static string Description(int number) => number % 2 == 0 ? "Even adapter" : "Odd adapter";

	private static async Task<List<int>> ReadNumbersAsync(string path) => (await ReadPacketsAsync(path)).Select(Number).ToList();

	// Reads the file as another program would, while it may still be written.
	private static async Task<PcapngPacket[]> ReadPacketsAsync(string path) {
		await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
		var packets = new List<PcapngPacket>();
		await foreach (var packet in new PcapngReader(input).ReadPacketsAsync())
			packets.Add(packet);
		return packets.ToArray();
	}

	private static int Number(PcapngPacket packet) => EndianBitConverter.Big.ToInt32(packet.Data, 0);
}
