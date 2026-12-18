from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.credential import Credential


T = TypeVar("T", bound="CredentialRotation")

_WIRE_NAMES = camel_names(
    "Rotated",
    "Remaining",
)


@_attrs_define
class CredentialRotation:
    """
    Attributes:
        rotated (list[Credential]):
        remaining (int):
    """

    rotated: list[Credential]
    remaining: int
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        rotated = []
        for rotated_item_data in self.rotated:
            rotated_item = rotated_item_data.to_dict()
            rotated.append(rotated_item)

        remaining = self.remaining

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Rotated": rotated,
                "Remaining": remaining,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.credential import Credential  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        rotated = []
        _rotated = d.pop("Rotated")
        for rotated_item_data in _rotated:
            rotated_item = Credential.from_dict(rotated_item_data)

            rotated.append(rotated_item)

        remaining = d.pop("Remaining")

        credential_rotation = cls(
            rotated=rotated,
            remaining=remaining,
        )

        credential_rotation.additional_properties = d
        return credential_rotation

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
