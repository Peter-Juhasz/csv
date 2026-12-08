using System.IO.Pipelines;
using System.Text;

namespace PeterJuhasz.Text.Separated.Tests;

[TestClass]
public class SeparatedValuesWriterTests
{
	[TestMethod]
	public async Task WriteValue_RegularCase()
	{
		// Arrange
		using var stream = new MemoryStream();
		var pipe = PipeWriter.Create(stream);
		var options = SeparatedValuesWriterOptions.Csv;
		var writer = new SeparatedValuesWriter(pipe, options);

		// Act
		writer.WriteValue("hello");
		writer.WriteValue("world");
		writer.WriteLine();
		await writer.FlushAsync(default);

		// Assert
		var result = Encoding.UTF8.GetString(stream.ToArray());
		Assert.AreEqual("hello,world\n", result);
	}

	[TestMethod]
	public async Task WriteValue_QuoteInValue()
	{
		// Arrange
		using var stream = new MemoryStream();
		var pipe = PipeWriter.Create(stream);
		var options = SeparatedValuesWriterOptions.Csv;
		var writer = new SeparatedValuesWriter(pipe, options);

		// Act
		writer.WriteValue("say \"hello\"");
		writer.WriteValue("quote\"test");
		writer.WriteLine();
		await writer.FlushAsync(default);

		// Assert
		var result = Encoding.UTF8.GetString(stream.ToArray());
		Assert.AreEqual("\"say \"\"hello\"\"\",\"quote\"\"test\"\n", result);
	}

	[TestMethod]
	public async Task WriteValue_NewLineInValue()
	{
		// Arrange
		using var stream = new MemoryStream();
		var pipe = PipeWriter.Create(stream);
		var options = SeparatedValuesWriterOptions.Csv;
		var writer = new SeparatedValuesWriter(pipe, options);

		// Act
		writer.WriteValue("line1\nline2");
		writer.WriteValue("line1\nline2");
		writer.WriteLine();
		await writer.FlushAsync(default);

		// Assert
		var result = Encoding.UTF8.GetString(stream.ToArray());
		Assert.AreEqual("\"line1\nline2\",\"line1\nline2\"\n", result);
	}

	[TestMethod]
	public async Task WriteValue_SpecialCharacters()
	{
		// Arrange
		using var stream = new MemoryStream();
		var pipe = PipeWriter.Create(stream);
		var options = SeparatedValuesWriterOptions.Csv;
		var writer = new SeparatedValuesWriter(pipe, options);

		// Act
		writer.WriteValue("value,with,commas");
		writer.WriteValue("value;with;semicolons");
		writer.WriteValue("value\twith\ttabs");
		writer.WriteValue("émojis 🚀 and ñ");
		writer.WriteLine();
		await writer.FlushAsync(default);

		// Assert
		var result = Encoding.UTF8.GetString(stream.ToArray());
		Assert.AreEqual("\"value,with,commas\",value;with;semicolons,value\twith\ttabs,émojis 🚀 and ñ\n", result);
	}

	[TestMethod]
	public async Task WriteValue_CustomDelimiterAndQuote()
	{
		// Arrange
		using var stream = new MemoryStream();
		var pipe = PipeWriter.Create(stream);
		var options = new SeparatedValuesWriterOptions(Delimiter: ';', Quote: '\'');
		var writer = new SeparatedValuesWriter(pipe, options);

		// Act
		writer.WriteValue("value");
		writer.WriteValue("value'with'quotes");
		writer.WriteLine();
		await writer.FlushAsync(default);

		// Assert
		var result = Encoding.UTF8.GetString(stream.ToArray());
		Assert.AreEqual("value;'value''with''quotes'\n", result);
	}

	[TestMethod]
	public async Task WriteValue_NullValue()
	{
		// Arrange
		using var stream = new MemoryStream();
		var pipe = PipeWriter.Create(stream);
		var options = SeparatedValuesWriterOptions.Csv;
		var writer = new SeparatedValuesWriter(pipe, options);

		// Act
		writer.WriteValue("first");
		writer.WriteValue((string?)null);
		writer.WriteValue("third");
		writer.WriteLine();
		await writer.FlushAsync(default);

		// Assert
		var result = Encoding.UTF8.GetString(stream.ToArray());
		Assert.AreEqual("first,,third\n", result);
	}

	[TestMethod]
	public async Task WriteValue_EmptyValue()
	{
		// Arrange
		using var stream = new MemoryStream();
		var pipe = PipeWriter.Create(stream);
		var options = SeparatedValuesWriterOptions.Csv;
		var writer = new SeparatedValuesWriter(pipe, options);

		// Act
		writer.WriteValue("first");
		writer.WriteValue("");
		writer.WriteValue("third");
		writer.WriteLine();
		await writer.FlushAsync(default);

		// Assert
		var result = Encoding.UTF8.GetString(stream.ToArray());
		Assert.AreEqual("first,,third\n", result);
	}

	[TestMethod]
	public async Task WriteHeader_WithCustomOptions()
	{
		// Arrange
		using var stream = new MemoryStream();
		var pipe = PipeWriter.Create(stream);
		var options = new SeparatedValuesWriterOptions(HasHeader: true);
		var writer = new SeparatedValuesWriter(pipe, options);

		// Act
		writer.WriteHeader("Name");
		writer.WriteHeader("Value");
		writer.WriteLine();
		writer.WriteValue("Test");
		writer.WriteValue("123");
		writer.WriteLine();
		await writer.FlushAsync(default);

		// Assert
		var result = Encoding.UTF8.GetString(stream.ToArray());
		Assert.AreEqual("Name,Value\nTest,123\n", result);
	}

	[TestMethod]
	[DataRow(0L, "\"2026-11-10T12:34:56Z\"", DisplayName = "UTC in whole seconds")]
	[DataRow(1_230_000L, "\"2026-11-10T12:34:56.1230000+00:00\"", DisplayName = "UTC with milliseconds")]
	[DataRow(5L, "\"2026-11-10T12:34:56.0000005+00:00\"", DisplayName = "UTC with ticks")]
	public async Task WriteValue_DateTimeOffset_Utc(long ticks, string expected)
	{
		// Arrange
		using var stream = new MemoryStream();
		var pipe = PipeWriter.Create(stream);
		var writer = new SeparatedValuesWriter(pipe, SeparatedValuesWriterOptions.Csv);

		// Act
		writer.WriteValue(new DateTimeOffset(2026, 11, 10, 12, 34, 56, TimeSpan.Zero).AddTicks(ticks));
		await writer.FlushAsync(default);

		// Assert
		Assert.AreEqual(expected, Encoding.UTF8.GetString(stream.ToArray()));
	}

	[TestMethod]
	public async Task WriteValue_DateTimeOffset_WithOffset()
	{
		// Arrange
		using var stream = new MemoryStream();
		var pipe = PipeWriter.Create(stream);
		var writer = new SeparatedValuesWriter(pipe, SeparatedValuesWriterOptions.Csv);

		// Act
		writer.WriteValue(new DateTimeOffset(2026, 11, 10, 12, 34, 56, TimeSpan.FromHours(2)));
		await writer.FlushAsync(default);

		// Assert
		Assert.AreEqual("\"2026-11-10T12:34:56.0000000+02:00\"", Encoding.UTF8.GetString(stream.ToArray()));
	}

	[TestMethod]
	public async Task WriteValue_DateTimeOffset_IsReadAsWritten()
	{
		// Arrange
		DateTimeOffset[] values =
		[
			new(2026, 11, 10, 12, 34, 56, TimeSpan.Zero),
			new DateTimeOffset(2026, 11, 10, 12, 34, 56, 123, TimeSpan.Zero).AddTicks(4567),
			new(2026, 11, 10, 12, 34, 56, TimeSpan.FromHours(-5)),
		];
		using var stream = new MemoryStream();
		var pipe = PipeWriter.Create(stream);
		var writer = new SeparatedValuesWriter(pipe, SeparatedValuesWriterOptions.Csv);

		// Act
		writer.WriteHeader(nameof(TestRecordDate.D));
		writer.WriteLine();
		foreach (var value in values)
		{
			writer.WriteValue(value);
			writer.WriteLine();
		}
		await writer.FlushAsync(default);
		stream.Position = 0;
		var records = await new SeparatedValuesReader<TestRecordDate>(SeparatedValuesReaderOptions.Csv).ReadAsync(stream, default).ToListAsync(default);

		// Assert
		Assert.AreSequenceEqual(values, records.Select(static r => r.D));
		// equality of DateTimeOffset ignores the offset
		Assert.AreSequenceEqual(values.Select(static v => v.Offset), records.Select(static r => r.D.Offset));
	}

	sealed record class TestRecordDate(
		DateTimeOffset D
	);

	[TestMethod]
	public async Task WriteLine_CustomNewLine()
	{
		// Arrange
		using var stream = new MemoryStream();
		var pipe = PipeWriter.Create(stream);
		var options = new SeparatedValuesWriterOptions(NewLine: "\n");
		var writer = new SeparatedValuesWriter(pipe, options);

		// Act
		writer.WriteValue("first");
		writer.WriteValue("second");
		writer.WriteLine();
		await writer.FlushAsync(default);

		// Assert
		var result = Encoding.UTF8.GetString(stream.ToArray());
		Assert.AreEqual("first,second\n", result);
	}
}