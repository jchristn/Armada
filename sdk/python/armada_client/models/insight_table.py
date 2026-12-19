from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.insight_row import InsightRow


T = TypeVar("T", bound="InsightTable")

_WIRE_NAMES = camel_names(
    "Id",
    "Title",
    "Columns",
    "Rows",
    "TotalRows",
    "Dropped",
    "Note",
)


@_attrs_define
class InsightTable:
    """
    Attributes:
        id (str):
        title (str):
        columns (list[str]):
        rows (list[InsightRow]):
        total_rows (int):
        dropped (int):
        note (None | str | Unset):
    """

    id: str
    title: str
    columns: list[str]
    rows: list[InsightRow]
    total_rows: int
    dropped: int
    note: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        title = self.title

        columns = self.columns

        rows = []
        for rows_item_data in self.rows:
            rows_item = rows_item_data.to_dict()
            rows.append(rows_item)

        total_rows = self.total_rows

        dropped = self.dropped

        note: None | str | Unset
        if isinstance(self.note, Unset):
            note = UNSET
        else:
            note = self.note

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Title": title,
                "Columns": columns,
                "Rows": rows,
                "TotalRows": total_rows,
                "Dropped": dropped,
            }
        )
        if note is not UNSET:
            field_dict["Note"] = note

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.insight_row import InsightRow  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        title = d.pop("Title")

        columns = cast(list[str], d.pop("Columns"))

        rows = []
        _rows = d.pop("Rows")
        for rows_item_data in _rows:
            rows_item = InsightRow.from_dict(rows_item_data)

            rows.append(rows_item)

        total_rows = d.pop("TotalRows")

        dropped = d.pop("Dropped")

        def _parse_note(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        note = _parse_note(d.pop("Note", UNSET))

        insight_table = cls(
            id=id,
            title=title,
            columns=columns,
            rows=rows,
            total_rows=total_rows,
            dropped=dropped,
            note=note,
        )

        insight_table.additional_properties = d
        return insight_table

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
