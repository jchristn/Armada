from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_truncated_field import BlackBoxTruncatedField


T = TypeVar("T", bound="BlackBoxTruncation")

_WIRE_NAMES = camel_names(
    "Fields",
    "FieldTotal",
    "TimedOut",
    "Notes",
)


@_attrs_define
class BlackBoxTruncation:
    """
    Attributes:
        fields (list[BlackBoxTruncatedField]):
        field_total (int):
        timed_out (bool):
        notes (list[str]):
    """

    fields: list[BlackBoxTruncatedField]
    field_total: int
    timed_out: bool
    notes: list[str]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        fields = []
        for fields_item_data in self.fields:
            fields_item = fields_item_data.to_dict()
            fields.append(fields_item)

        field_total = self.field_total

        timed_out = self.timed_out

        notes = self.notes

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Fields": fields,
                "FieldTotal": field_total,
                "TimedOut": timed_out,
                "Notes": notes,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_truncated_field import BlackBoxTruncatedField  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        fields = []
        _fields = d.pop("Fields")
        for fields_item_data in _fields:
            fields_item = BlackBoxTruncatedField.from_dict(fields_item_data)

            fields.append(fields_item)

        field_total = d.pop("FieldTotal")

        timed_out = d.pop("TimedOut")

        notes = cast(list[str], d.pop("Notes"))

        black_box_truncation = cls(
            fields=fields,
            field_total=field_total,
            timed_out=timed_out,
            notes=notes,
        )

        black_box_truncation.additional_properties = d
        return black_box_truncation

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
