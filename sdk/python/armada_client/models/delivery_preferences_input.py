from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.delivery_kind_preference_input import DeliveryKindPreferenceInput
    from ..models.delivery_tier_preference_input import DeliveryTierPreferenceInput
    from ..models.quiet_hours_input import QuietHoursInput


T = TypeVar("T", bound="DeliveryPreferencesInput")

_WIRE_NAMES = camel_names(
    "UserId",
    "Tiers",
    "Kinds",
    "QuietHours",
)


@_attrs_define
class DeliveryPreferencesInput:
    """
    Attributes:
        user_id (str | Unset):
        tiers (list[DeliveryTierPreferenceInput] | Unset):
        kinds (list[DeliveryKindPreferenceInput] | Unset):
        quiet_hours (None | QuietHoursInput | Unset):
    """

    user_id: str | Unset = UNSET
    tiers: list[DeliveryTierPreferenceInput] | Unset = UNSET
    kinds: list[DeliveryKindPreferenceInput] | Unset = UNSET
    quiet_hours: None | QuietHoursInput | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.quiet_hours_input import QuietHoursInput  # noqa: PLC0415

        user_id = self.user_id

        tiers: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.tiers, Unset):
            tiers = []
            for tiers_item_data in self.tiers:
                tiers_item = tiers_item_data.to_dict()
                tiers.append(tiers_item)

        kinds: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.kinds, Unset):
            kinds = []
            for kinds_item_data in self.kinds:
                kinds_item = kinds_item_data.to_dict()
                kinds.append(kinds_item)

        quiet_hours: dict[str, Any] | None | Unset
        if isinstance(self.quiet_hours, Unset):
            quiet_hours = UNSET
        elif isinstance(self.quiet_hours, QuietHoursInput):
            quiet_hours = self.quiet_hours.to_dict()
        else:
            quiet_hours = self.quiet_hours

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if tiers is not UNSET:
            field_dict["Tiers"] = tiers
        if kinds is not UNSET:
            field_dict["Kinds"] = kinds
        if quiet_hours is not UNSET:
            field_dict["QuietHours"] = quiet_hours

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.delivery_kind_preference_input import DeliveryKindPreferenceInput  # noqa: PLC0415
        from ..models.delivery_tier_preference_input import DeliveryTierPreferenceInput  # noqa: PLC0415
        from ..models.quiet_hours_input import QuietHoursInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        user_id = d.pop("UserId", UNSET)

        _tiers = d.pop("Tiers", UNSET)
        tiers: list[DeliveryTierPreferenceInput] | Unset = UNSET
        if _tiers is not UNSET:
            tiers = []
            for tiers_item_data in _tiers:
                tiers_item = DeliveryTierPreferenceInput.from_dict(tiers_item_data)

                tiers.append(tiers_item)

        _kinds = d.pop("Kinds", UNSET)
        kinds: list[DeliveryKindPreferenceInput] | Unset = UNSET
        if _kinds is not UNSET:
            kinds = []
            for kinds_item_data in _kinds:
                kinds_item = DeliveryKindPreferenceInput.from_dict(kinds_item_data)

                kinds.append(kinds_item)

        def _parse_quiet_hours(data: object) -> None | QuietHoursInput | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                quiet_hours_type_0 = QuietHoursInput.from_dict(data)

                return quiet_hours_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | QuietHoursInput | Unset, data)

        quiet_hours = _parse_quiet_hours(d.pop("QuietHours", UNSET))

        delivery_preferences_input = cls(
            user_id=user_id,
            tiers=tiers,
            kinds=kinds,
            quiet_hours=quiet_hours,
        )

        delivery_preferences_input.additional_properties = d
        return delivery_preferences_input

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
