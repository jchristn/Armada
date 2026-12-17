from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="UsageReservationEstimate")

_WIRE_NAMES = camel_names(
    "WindowName",
    "ActivePercent",
    "UnsettledPercent",
    "WindowMinutes",
    "Model",
)


@_attrs_define
class UsageReservationEstimate:
    """
    Attributes:
        window_name (str):
        active_percent (float):
        unsettled_percent (float):
        window_minutes (int | None | Unset):
        model (None | str | Unset):
    """

    window_name: str
    active_percent: float
    unsettled_percent: float
    window_minutes: int | None | Unset = UNSET
    model: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        window_name = self.window_name

        active_percent = self.active_percent

        unsettled_percent = self.unsettled_percent

        window_minutes: int | None | Unset
        if isinstance(self.window_minutes, Unset):
            window_minutes = UNSET
        else:
            window_minutes = self.window_minutes

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "WindowName": window_name,
                "ActivePercent": active_percent,
                "UnsettledPercent": unsettled_percent,
            }
        )
        if window_minutes is not UNSET:
            field_dict["WindowMinutes"] = window_minutes
        if model is not UNSET:
            field_dict["Model"] = model

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        window_name = d.pop("WindowName")

        active_percent = d.pop("ActivePercent")

        unsettled_percent = d.pop("UnsettledPercent")

        def _parse_window_minutes(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        window_minutes = _parse_window_minutes(d.pop("WindowMinutes", UNSET))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        usage_reservation_estimate = cls(
            window_name=window_name,
            active_percent=active_percent,
            unsettled_percent=unsettled_percent,
            window_minutes=window_minutes,
            model=model,
        )

        usage_reservation_estimate.additional_properties = d
        return usage_reservation_estimate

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
