from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.duty_enum import DutyEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RemoteAnnouncement")

_WIRE_NAMES = camel_names(
    "CardUrl",
    "LifetimeSeconds",
    "Duties",
)


@_attrs_define
class RemoteAnnouncement:
    """
    Attributes:
        card_url (None | str | Unset):
        lifetime_seconds (int | Unset):
        duties (list[DutyEnum] | None | Unset):
    """

    card_url: None | str | Unset = UNSET
    lifetime_seconds: int | Unset = UNSET
    duties: list[DutyEnum] | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        card_url: None | str | Unset
        if isinstance(self.card_url, Unset):
            card_url = UNSET
        else:
            card_url = self.card_url

        lifetime_seconds = self.lifetime_seconds

        duties: list[str] | None | Unset
        if isinstance(self.duties, Unset):
            duties = UNSET
        elif isinstance(self.duties, list):
            duties = []
            for duties_type_0_item_data in self.duties:
                duties_type_0_item = duties_type_0_item_data.value
                duties.append(duties_type_0_item)

        else:
            duties = self.duties

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if card_url is not UNSET:
            field_dict["CardUrl"] = card_url
        if lifetime_seconds is not UNSET:
            field_dict["LifetimeSeconds"] = lifetime_seconds
        if duties is not UNSET:
            field_dict["Duties"] = duties

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_card_url(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        card_url = _parse_card_url(d.pop("CardUrl", UNSET))

        lifetime_seconds = d.pop("LifetimeSeconds", UNSET)

        def _parse_duties(data: object) -> list[DutyEnum] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                duties_type_0 = []
                _duties_type_0 = data
                for duties_type_0_item_data in _duties_type_0:
                    duties_type_0_item = DutyEnum(duties_type_0_item_data)

                    duties_type_0.append(duties_type_0_item)

                return duties_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[DutyEnum] | None | Unset, data)

        duties = _parse_duties(d.pop("Duties", UNSET))

        remote_announcement = cls(
            card_url=card_url,
            lifetime_seconds=lifetime_seconds,
            duties=duties,
        )

        remote_announcement.additional_properties = d
        return remote_announcement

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
