from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.model_alert import ModelAlert
    from ..models.model_alert_action_record import ModelAlertActionRecord


T = TypeVar("T", bound="ModelAlertApplyResult")

_WIRE_NAMES = camel_names(
    "Record",
    "Alert",
)


@_attrs_define
class ModelAlertApplyResult:
    """
    Attributes:
        record (ModelAlertActionRecord):
        alert (ModelAlert):
    """

    record: ModelAlertActionRecord
    alert: ModelAlert
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        record = self.record.to_dict()

        alert = self.alert.to_dict()

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Record": record,
                "Alert": alert,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_alert import ModelAlert  # noqa: PLC0415
        from ..models.model_alert_action_record import ModelAlertActionRecord  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        record = ModelAlertActionRecord.from_dict(d.pop("Record"))

        alert = ModelAlert.from_dict(d.pop("Alert"))

        model_alert_apply_result = cls(
            record=record,
            alert=alert,
        )

        model_alert_apply_result.additional_properties = d
        return model_alert_apply_result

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
