from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.authority_kind_enum import AuthorityKindEnum
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.authority_preview_grant import AuthorityPreviewGrant


T = TypeVar("T", bound="AuthorityPreviewLine")

_WIRE_NAMES = camel_names(
    "Kind",
    "WithoutAsking",
    "Text",
    "ItemIds",
    "Grants",
    "CaptainsCanAnyway",
    "CanBeGranted",
)


@_attrs_define
class AuthorityPreviewLine:
    """
    Attributes:
        kind (AuthorityKindEnum):
        without_asking (bool):
        text (str):
        item_ids (list[str]):
        grants (list[AuthorityPreviewGrant]):
        captains_can_anyway (bool):
        can_be_granted (bool):
    """

    kind: AuthorityKindEnum
    without_asking: bool
    text: str
    item_ids: list[str]
    grants: list[AuthorityPreviewGrant]
    captains_can_anyway: bool
    can_be_granted: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        kind = self.kind.value

        without_asking = self.without_asking

        text = self.text

        item_ids = self.item_ids

        grants = []
        for grants_item_data in self.grants:
            grants_item = grants_item_data.to_dict()
            grants.append(grants_item)

        captains_can_anyway = self.captains_can_anyway

        can_be_granted = self.can_be_granted

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Kind": kind,
                "WithoutAsking": without_asking,
                "Text": text,
                "ItemIds": item_ids,
                "Grants": grants,
                "CaptainsCanAnyway": captains_can_anyway,
                "CanBeGranted": can_be_granted,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.authority_preview_grant import AuthorityPreviewGrant  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        kind = AuthorityKindEnum(d.pop("Kind"))

        without_asking = d.pop("WithoutAsking")

        text = d.pop("Text")

        item_ids = cast(list[str], d.pop("ItemIds"))

        grants = []
        _grants = d.pop("Grants")
        for grants_item_data in _grants:
            grants_item = AuthorityPreviewGrant.from_dict(grants_item_data)

            grants.append(grants_item)

        captains_can_anyway = d.pop("CaptainsCanAnyway")

        can_be_granted = d.pop("CanBeGranted")

        authority_preview_line = cls(
            kind=kind,
            without_asking=without_asking,
            text=text,
            item_ids=item_ids,
            grants=grants,
            captains_can_anyway=captains_can_anyway,
            can_be_granted=can_be_granted,
        )

        authority_preview_line.additional_properties = d
        return authority_preview_line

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
