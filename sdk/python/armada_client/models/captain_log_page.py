from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.captain_log_entry import CaptainLogEntry


T = TypeVar("T", bound="CaptainLogPage")

_WIRE_NAMES = camel_names(
    "CaptainId",
    "Log",
    "Lines",
    "TotalLines",
    "Entries",
)


@_attrs_define
class CaptainLogPage:
    """
    Attributes:
        captain_id (str):
        log (str):
        lines (int):
        total_lines (int):
        entries (list[CaptainLogEntry] | None | Unset):
    """

    captain_id: str
    log: str
    lines: int
    total_lines: int
    entries: list[CaptainLogEntry] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        captain_id = self.captain_id

        log = self.log

        lines = self.lines

        total_lines = self.total_lines

        entries: list[dict[str, Any]] | None | Unset
        if isinstance(self.entries, Unset):
            entries = UNSET
        elif isinstance(self.entries, list):
            entries = []
            for entries_type_0_item_data in self.entries:
                entries_type_0_item = entries_type_0_item_data.to_dict()
                entries.append(entries_type_0_item)

        else:
            entries = self.entries

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "CaptainId": captain_id,
                "Log": log,
                "Lines": lines,
                "TotalLines": total_lines,
            }
        )
        if entries is not UNSET:
            field_dict["Entries"] = entries

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_log_entry import CaptainLogEntry  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        captain_id = d.pop("CaptainId")

        log = d.pop("Log")

        lines = d.pop("Lines")

        total_lines = d.pop("TotalLines")

        def _parse_entries(data: object) -> list[CaptainLogEntry] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                entries_type_0 = []
                _entries_type_0 = data
                for entries_type_0_item_data in _entries_type_0:
                    entries_type_0_item = CaptainLogEntry.from_dict(entries_type_0_item_data)

                    entries_type_0.append(entries_type_0_item)

                return entries_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[CaptainLogEntry] | None | Unset, data)

        entries = _parse_entries(d.pop("Entries", UNSET))

        captain_log_page = cls(
            captain_id=captain_id,
            log=log,
            lines=lines,
            total_lines=total_lines,
            entries=entries,
        )

        captain_log_page.additional_properties = d
        return captain_log_page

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
