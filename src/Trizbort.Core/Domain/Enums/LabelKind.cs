namespace Trizbort.Domain.Enums;

/// <summary>
///   What a label is (Lee, 4 Dec 2026): a label, one line of plain text (a title, a name), or a note, written in
///   Markdown (headings, lists, tables, room links). Each label style is for one kind, and a label's kind decides which
///   styles it can take; there's no Markdown tick box.
/// </summary>
public enum LabelKind
{
  Label,
  Note
}
