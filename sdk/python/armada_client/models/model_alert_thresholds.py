from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.model_alert_threshold import ModelAlertThreshold


T = TypeVar("T", bound="ModelAlertThresholds")

_WIRE_NAMES = camel_names(
    "Defaults",
    "Overrides",
)


@_attrs_define
class ModelAlertThresholds:
    """
    Attributes:
        defaults (ModelAlertThreshold):
        overrides (list[ModelAlertThreshold]):
    """

    defaults: ModelAlertThreshold
    overrides: list[ModelAlertThreshold]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        defaults = self.defaults.to_dict()

        overrides = []
        for overrides_item_data in self.overrides:
            overrides_item = overrides_item_data.to_dict()
            overrides.append(overrides_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Defaults": defaults,
                "Overrides": overrides,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_alert_threshold import ModelAlertThreshold  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        defaults = ModelAlertThreshold.from_dict(d.pop("Defaults"))

        overrides = []
        _overrides = d.pop("Overrides")
        for overrides_item_data in _overrides:
            overrides_item = ModelAlertThreshold.from_dict(overrides_item_data)

            overrides.append(overrides_item)

        model_alert_thresholds = cls(
            defaults=defaults,
            overrides=overrides,
        )

        model_alert_thresholds.additional_properties = d
        return model_alert_thresholds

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
