from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.delivery_kind_preference import DeliveryKindPreference
    from ..models.delivery_tier_preference import DeliveryTierPreference
    from ..models.quiet_hours import QuietHours


T = TypeVar("T", bound="DeliveryPreferences")

_WIRE_NAMES = camel_names(
    "UserId",
    "Tiers",
    "Kinds",
    "QuietHours",
)


@_attrs_define
class DeliveryPreferences:
    """
    Attributes:
        user_id (str):
        tiers (list[DeliveryTierPreference]):
        kinds (list[DeliveryKindPreference]):
        quiet_hours (None | QuietHours | Unset):
    """

    user_id: str
    tiers: list[DeliveryTierPreference]
    kinds: list[DeliveryKindPreference]
    quiet_hours: None | QuietHours | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.quiet_hours import QuietHours  # noqa: PLC0415

        user_id = self.user_id

        tiers = []
        for tiers_item_data in self.tiers:
            tiers_item = tiers_item_data.to_dict()
            tiers.append(tiers_item)

        kinds = []
        for kinds_item_data in self.kinds:
            kinds_item = kinds_item_data.to_dict()
            kinds.append(kinds_item)

        quiet_hours: dict[str, Any] | None | Unset
        if isinstance(self.quiet_hours, Unset):
            quiet_hours = UNSET
        elif isinstance(self.quiet_hours, QuietHours):
            quiet_hours = self.quiet_hours.to_dict()
        else:
            quiet_hours = self.quiet_hours

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "UserId": user_id,
                "Tiers": tiers,
                "Kinds": kinds,
            }
        )
        if quiet_hours is not UNSET:
            field_dict["QuietHours"] = quiet_hours

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.delivery_kind_preference import DeliveryKindPreference  # noqa: PLC0415
        from ..models.delivery_tier_preference import DeliveryTierPreference  # noqa: PLC0415
        from ..models.quiet_hours import QuietHours  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        user_id = d.pop("UserId")

        tiers = []
        _tiers = d.pop("Tiers")
        for tiers_item_data in _tiers:
            tiers_item = DeliveryTierPreference.from_dict(tiers_item_data)

            tiers.append(tiers_item)

        kinds = []
        _kinds = d.pop("Kinds")
        for kinds_item_data in _kinds:
            kinds_item = DeliveryKindPreference.from_dict(kinds_item_data)

            kinds.append(kinds_item)

        def _parse_quiet_hours(data: object) -> None | QuietHours | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                quiet_hours_type_0 = QuietHours.from_dict(data)

                return quiet_hours_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | QuietHours | Unset, data)

        quiet_hours = _parse_quiet_hours(d.pop("QuietHours", UNSET))

        delivery_preferences = cls(
            user_id=user_id,
            tiers=tiers,
            kinds=kinds,
            quiet_hours=quiet_hours,
        )

        delivery_preferences.additional_properties = d
        return delivery_preferences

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
