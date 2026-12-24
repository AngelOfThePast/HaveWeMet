using System.Buffers.Binary;
using System.Collections;
using System.Collections.Frozen;
using System.Reflection;
using System.Text;
using Lumina.Data.Structs.Excel;
using Lumina.Excel;
using Lumina.Text.ReadOnly;

namespace ProcessingTests;

// Adds made-up rows to the game's sheets, in this program's memory only. The game's own files are never changed.
public static class GameSheetEditor
{
    #region Fields

    private const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
    private const int NoRow = -1;

    #endregion

    #region Properties

    private static Dictionary<(Type Sheet, string Property), ExcelColumnDefinition> Columns { get; } = [];

    #endregion

    #region Actions

    // The next free number in the sheet.
    public static uint Add<T>(ExcelModule excel, uint copied_row_id, params (string Property, object Value)[] changes) where T : struct, IExcelRow<T>
    {
        var newRowId = excel.GetSheet<T>().Last().RowId + 1;
        Put<T>(excel, newRowId, copied_row_id, changes);
        return newRowId;
    }

    // A row that is there already is replaced, like the empty ones the game keeps for later.
    public static void Put<T>(ExcelModule excel, uint row_id, uint copied_row_id, params (string Property, object Value)[] changes) where T : struct, IExcelRow<T>
    {
        var sheet = excel.GetSheet<T>().RawSheet;
        var bytes = CopyOf<T>(sheet, excel.GetSheet<T>().GetRow(copied_row_id));
        foreach (var (property, value) in changes)
        {
            Write(bytes, ColumnOf<T>(sheet, property), value, FixedSize(sheet));
        }

        Insert(sheet, row_id, [.. bytes]);
        var addedRow = excel.GetSheet<T>().GetRow(row_id);
        foreach (var (property, value) in changes)
        {
            var saved = Describe(typeof(T).GetProperty(property)!.GetValue(addedRow));
            if (saved != $"{value}")
            {
                throw new InvalidOperationException($"{typeof(T).Name} {row_id} {property} is {saved} instead of {value}");
            }
        }
    }

    private static void Insert(RawExcelSheet sheet, uint row_id, byte[] bytes)
    {
        var pages = Get<ExcelPage[]>(sheet, "_pages");
        Set(sheet, "_pages", pages.Append(PageOf(sheet, bytes)).ToArray());

        var rows = Get<Array>(sheet, "_rowOffsetLookupTable");
        var indexes = Get<int[]>(sheet, "_rowIndexLookupArray");
        var slot = (int)(row_id - Get<uint>(sheet, "_rowIndexLookupArrayOffset"));
        var place = slot < indexes.Length ? indexes[slot] : NoRow;
        var isNew = place == NoRow;
        var newRows = Array.CreateInstance(rows.GetType().GetElementType()!, rows.Length + (isNew ? 1 : 0));
        rows.CopyTo(newRows, 0);
        place = isNew ? rows.Length : place;
        newRows.SetValue(RowAt(rows.GetValue(0)!, row_id, (ushort)pages.Length), place);
        Set(sheet, "_rowOffsetLookupTable", newRows);
        Set(sheet, "<Count>k__BackingField", newRows.Length);

        var newIndexes = Enumerable.Repeat(NoRow, Math.Max(indexes.Length, slot + 1)).ToArray();
        indexes.CopyTo(newIndexes, 0);
        newIndexes[slot] = place;
        Set(sheet, "_rowIndexLookupArray", newIndexes);
    }

    private static object RowAt(object any_row, uint row_id, ushort page_index)
    {
        SetHidden(any_row, "<RowId>k__BackingField", row_id);
        SetHidden(any_row, "<Offset>k__BackingField", 0u);
        SetHidden(any_row, "<PageIndex>k__BackingField", page_index);
        return any_row;
    }

    #endregion

    #region Bytes

    // A row is its columns at fixed places, then its texts. The texts are written again, since a copied one points into its old page.
    private static List<byte> CopyOf<T>(RawExcelSheet sheet, T row) where T : struct, IExcelRow<T>
    {
        var page = row.ExcelPage;
        var size = FixedSize(sheet);
        var bytes = Enumerable.Range(0, size).Select(i => page.ReadUInt8(row.RowOffset + (nuint)i)).ToList();
        foreach (var column in sheet.Columns.Where(c => c.Type == ExcelColumnDataType.String))
        {
            WriteText(bytes, column, page.ReadString(row.RowOffset + column.Offset, row.RowOffset).Data.ToArray(), size);
        }

        return bytes;
    }

    private static void Write(List<byte> bytes, ExcelColumnDefinition column, object value, int fixed_size)
    {
        if (value is string text)
        {
            WriteText(bytes, column, Encoding.UTF8.GetBytes(text), fixed_size);
            return;
        }

        if (column.Type >= ExcelColumnDataType.PackedBool0)
        {
            var bit = (byte)(1 << (column.Type - ExcelColumnDataType.PackedBool0));
            bytes[column.Offset] = (byte)(Convert.ToBoolean(value) ? bytes[column.Offset] | bit : bytes[column.Offset] & ~bit);
            return;
        }

        var size = SizeOf(column.Type);
        var number = new byte[sizeof(long)];
        BinaryPrimitives.WriteInt64BigEndian(number, Convert.ToInt64(value));
        for (var index = 0; index < size; index++)
        {
            bytes[column.Offset + index] = number[sizeof(long) - size + index];
        }
    }

    private static void WriteText(List<byte> bytes, ExcelColumnDefinition column, byte[] text, int fixed_size)
    {
        var place = new byte[sizeof(uint)];
        BinaryPrimitives.WriteUInt32BigEndian(place, (uint)(bytes.Count - fixed_size));
        for (var index = 0; index < place.Length; index++)
        {
            bytes[column.Offset + index] = place[index];
        }

        bytes.AddRange(text);
        bytes.Add(0);
    }

    private static int SizeOf(ExcelColumnDataType type)
    {
        return type switch
        {
            ExcelColumnDataType.Bool or ExcelColumnDataType.Int8 or ExcelColumnDataType.UInt8 => 1,
            ExcelColumnDataType.Int16 or ExcelColumnDataType.UInt16 => 2,
            ExcelColumnDataType.Int32 or ExcelColumnDataType.UInt32 => 4,
            ExcelColumnDataType.Int64 or ExcelColumnDataType.UInt64 => 8,
            _ => throw new NotSupportedException($"{type}"),
        };
    }

    #endregion

    #region Columns

    // Lumina doesn't say which column a property reads, so this fills one column at a time until the property changes.
    private static ExcelColumnDefinition ColumnOf<T>(RawExcelSheet sheet, string property) where T : struct, IExcelRow<T>
    {
        if (Columns.TryGetValue((typeof(T), property), out var known))
        {
            return known;
        }

        var empty = Probe<T>(sheet, property, null);
        foreach (var column in sheet.Columns)
        {
            if (column.Type != ExcelColumnDataType.Float32 && Probe<T>(sheet, property, column) != empty)
            {
                return Columns[(typeof(T), property)] = column;
            }
        }

        throw new InvalidOperationException($"no column found for {typeof(T).Name}.{property}");
    }

    private static string Probe<T>(RawExcelSheet sheet, string property, ExcelColumnDefinition? filled) where T : struct, IExcelRow<T>
    {
        var size = FixedSize(sheet);
        var bytes = new byte[size].ToList();
        bytes.Add(0);
        if (filled != null)
        {
            Write(bytes, filled.Value, filled.Value.Type == ExcelColumnDataType.String ? "x" : 1, size);
        }

        var row = Activator.CreateInstance(typeof(T), PageOf(sheet, [.. bytes]), 0u, 0u);
        return Describe(typeof(T).GetProperty(property)!.GetValue(row));
    }

    private static string Describe(object? value)
    {
        return value switch
        {
            ReadOnlySeString text => text.ExtractText(),
            _ => $"{value?.GetType().GetProperty("RowId")?.GetValue(value) ?? value}",
        };
    }

    #endregion

    #region Helpers

    private static ExcelPage PageOf(RawExcelSheet sheet, byte[] bytes)
    {
        var constructor = typeof(ExcelPage).GetConstructor(Hidden, [typeof(RawExcelSheet), typeof(byte[]), typeof(ushort)])!;
        return (ExcelPage)constructor.Invoke([sheet, bytes, FixedSize(sheet)]);
    }

    private static ushort FixedSize(RawExcelSheet sheet) => Get<ushort>(Get<ExcelPage[]>(sheet, "_pages")[0], "dataOffset");

    private static T Get<T>(object owner, string field) => (T)(owner is RawExcelSheet ? typeof(RawExcelSheet) : owner.GetType()).GetField(field, Hidden)!.GetValue(owner)!;

    private static void Set(RawExcelSheet sheet, string field, object value) => typeof(RawExcelSheet).GetField(field, Hidden)!.SetValue(sheet, value);

    private static void SetHidden(object owner, string field, object value) => owner.GetType().GetField(field, Hidden)!.SetValue(owner, value);

    #endregion
}
