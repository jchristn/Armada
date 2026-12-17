from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ModelProfileCompatibilityRequest")

_WIRE_NAMES = camel_names(
    "CompatibleWith",
)


@_attrs_define
class ModelProfileCompatibilityRequest:
    """
    Attributes:
        compatible_with (list[str] | None | Unset):
    """

    compatible_with: list[str] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        compatible_with: list[str] | None | Unset
        if isinstance(self.compatible_with, Unset):
            compatible_with = UNSET
        elif isinstance(self.compatible_with, list):
            compatible_with = self.compatible_with

        else:
            compatible_with = self.compatible_with

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if compatible_with is not UNSET:
            field_dict["CompatibleWith"] = compatible_with

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_compatible_with(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                compatible_with_type_0 = cast(list[str], data)

                return compatible_with_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        compatible_with = _parse_compatible_with(d.pop("CompatibleWith", UNSET))

        model_profile_compatibility_request = cls(
            compatible_with=compatible_with,
        )

        model_profile_compatibility_request.additional_properties = d
        return model_profile_compatibility_request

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
