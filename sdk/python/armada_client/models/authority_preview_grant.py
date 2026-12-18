from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.authority_preview_limit import AuthorityPreviewLimit


T = TypeVar("T", bound="AuthorityPreviewGrant")

_WIRE_NAMES = camel_names(
    "Limits",
    "ItemId",
)


@_attrs_define
class AuthorityPreviewGrant:
    """
    Attributes:
        limits (list[AuthorityPreviewLimit]):
        item_id (None | str | Unset):
    """

    limits: list[AuthorityPreviewLimit]
    item_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        limits = []
        for limits_item_data in self.limits:
            limits_item = limits_item_data.to_dict()
            limits.append(limits_item)

        item_id: None | str | Unset
        if isinstance(self.item_id, Unset):
            item_id = UNSET
        else:
            item_id = self.item_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Limits": limits,
            }
        )
        if item_id is not UNSET:
            field_dict["ItemId"] = item_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_preview_limit import AuthorityPreviewLimit  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        limits = []
        _limits = d.pop("Limits")
        for limits_item_data in _limits:
            limits_item = AuthorityPreviewLimit.from_dict(limits_item_data)

            limits.append(limits_item)

        def _parse_item_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        item_id = _parse_item_id(d.pop("ItemId", UNSET))

        authority_preview_grant = cls(
            limits=limits,
            item_id=item_id,
        )

        authority_preview_grant.additional_properties = d
        return authority_preview_grant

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
