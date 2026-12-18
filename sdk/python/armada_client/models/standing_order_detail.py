from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.standing_order import StandingOrder
    from ..models.wake import Wake


T = TypeVar("T", bound="StandingOrderDetail")

_WIRE_NAMES = camel_names(
    "Order",
    "MinIntervalMinutes",
    "MaxIntervalMinutes",
    "RecentWakes",
    "EmployeeName",
    "OpenWake",
)


@_attrs_define
class StandingOrderDetail:
    """
    Attributes:
        order (StandingOrder):
        min_interval_minutes (int):
        max_interval_minutes (int):
        recent_wakes (list[Wake]):
        employee_name (None | str | Unset):
        open_wake (None | Unset | Wake):
    """

    order: StandingOrder
    min_interval_minutes: int
    max_interval_minutes: int
    recent_wakes: list[Wake]
    employee_name: None | str | Unset = UNSET
    open_wake: None | Unset | Wake = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.wake import Wake  # noqa: PLC0415

        order = self.order.to_dict()

        min_interval_minutes = self.min_interval_minutes

        max_interval_minutes = self.max_interval_minutes

        recent_wakes = []
        for recent_wakes_item_data in self.recent_wakes:
            recent_wakes_item = recent_wakes_item_data.to_dict()
            recent_wakes.append(recent_wakes_item)

        employee_name: None | str | Unset
        if isinstance(self.employee_name, Unset):
            employee_name = UNSET
        else:
            employee_name = self.employee_name

        open_wake: dict[str, Any] | None | Unset
        if isinstance(self.open_wake, Unset):
            open_wake = UNSET
        elif isinstance(self.open_wake, Wake):
            open_wake = self.open_wake.to_dict()
        else:
            open_wake = self.open_wake

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Order": order,
                "MinIntervalMinutes": min_interval_minutes,
                "MaxIntervalMinutes": max_interval_minutes,
                "RecentWakes": recent_wakes,
            }
        )
        if employee_name is not UNSET:
            field_dict["EmployeeName"] = employee_name
        if open_wake is not UNSET:
            field_dict["OpenWake"] = open_wake

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.standing_order import StandingOrder  # noqa: PLC0415
        from ..models.wake import Wake  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        order = StandingOrder.from_dict(d.pop("Order"))

        min_interval_minutes = d.pop("MinIntervalMinutes")

        max_interval_minutes = d.pop("MaxIntervalMinutes")

        recent_wakes = []
        _recent_wakes = d.pop("RecentWakes")
        for recent_wakes_item_data in _recent_wakes:
            recent_wakes_item = Wake.from_dict(recent_wakes_item_data)

            recent_wakes.append(recent_wakes_item)

        def _parse_employee_name(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_name = _parse_employee_name(d.pop("EmployeeName", UNSET))

        def _parse_open_wake(data: object) -> None | Unset | Wake:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                open_wake_type_0 = Wake.from_dict(data)

                return open_wake_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Unset | Wake, data)

        open_wake = _parse_open_wake(d.pop("OpenWake", UNSET))

        standing_order_detail = cls(
            order=order,
            min_interval_minutes=min_interval_minutes,
            max_interval_minutes=max_interval_minutes,
            recent_wakes=recent_wakes,
            employee_name=employee_name,
            open_wake=open_wake,
        )

        standing_order_detail.additional_properties = d
        return standing_order_detail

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
