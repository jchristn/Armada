from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.release_condition_enum import ReleaseConditionEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ReleaseConditionResult")

_WIRE_NAMES = camel_names(
    "Condition",
    "Holds",
    "Message",
    "RegistryId",
)


@_attrs_define
class ReleaseConditionResult:
    """
    Attributes:
        condition (ReleaseConditionEnum):
        holds (bool):
        message (str):
        registry_id (None | str | Unset):
    """

    condition: ReleaseConditionEnum
    holds: bool
    message: str
    registry_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        condition = self.condition.value

        holds = self.holds

        message = self.message

        registry_id: None | str | Unset
        if isinstance(self.registry_id, Unset):
            registry_id = UNSET
        else:
            registry_id = self.registry_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Condition": condition,
                "Holds": holds,
                "Message": message,
            }
        )
        if registry_id is not UNSET:
            field_dict["RegistryId"] = registry_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        condition = ReleaseConditionEnum(d.pop("Condition"))

        holds = d.pop("Holds")

        message = d.pop("Message")

        def _parse_registry_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        registry_id = _parse_registry_id(d.pop("RegistryId", UNSET))

        release_condition_result = cls(
            condition=condition,
            holds=holds,
            message=message,
            registry_id=registry_id,
        )

        release_condition_result.additional_properties = d
        return release_condition_result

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
