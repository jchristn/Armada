from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.black_box_config_value import BlackBoxConfigValue


T = TypeVar("T", bound="BlackBoxConfiguration")

_WIRE_NAMES = camel_names(
    "Values",
)


@_attrs_define
class BlackBoxConfiguration:
    """
    Attributes:
        values (list[BlackBoxConfigValue]):
    """

    values: list[BlackBoxConfigValue]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        values = []
        for values_item_data in self.values:
            values_item = values_item_data.to_dict()
            values.append(values_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Values": values,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.black_box_config_value import BlackBoxConfigValue  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        values = []
        _values = d.pop("Values")
        for values_item_data in _values:
            values_item = BlackBoxConfigValue.from_dict(values_item_data)

            values.append(values_item)

        black_box_configuration = cls(
            values=values,
        )

        black_box_configuration.additional_properties = d
        return black_box_configuration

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
