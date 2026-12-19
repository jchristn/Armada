from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.notification_delivery import NotificationDelivery


T = TypeVar("T", bound="NotificationTestResult")

_WIRE_NAMES = camel_names(
    "Delivery",
    "Delivered",
)


@_attrs_define
class NotificationTestResult:
    """
    Attributes:
        delivery (NotificationDelivery):
        delivered (bool):
    """

    delivery: NotificationDelivery
    delivered: bool
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        delivery = self.delivery.to_dict()

        delivered = self.delivered

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Delivery": delivery,
                "Delivered": delivered,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.notification_delivery import NotificationDelivery  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        delivery = NotificationDelivery.from_dict(d.pop("Delivery"))

        delivered = d.pop("Delivered")

        notification_test_result = cls(
            delivery=delivery,
            delivered=delivered,
        )

        notification_test_result.additional_properties = d
        return notification_test_result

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
