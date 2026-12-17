from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.model_alert_threshold_input import ModelAlertThresholdInput


T = TypeVar("T", bound="ModelAlertThresholdsInput")

_WIRE_NAMES = camel_names(
    "Defaults",
    "Overrides",
)


@_attrs_define
class ModelAlertThresholdsInput:
    """
    Attributes:
        defaults (ModelAlertThresholdInput | Unset):
        overrides (list[ModelAlertThresholdInput] | Unset):
    """

    defaults: ModelAlertThresholdInput | Unset = UNSET
    overrides: list[ModelAlertThresholdInput] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        defaults: dict[str, Any] | Unset = UNSET
        if not isinstance(self.defaults, Unset):
            defaults = self.defaults.to_dict()

        overrides: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.overrides, Unset):
            overrides = []
            for overrides_item_data in self.overrides:
                overrides_item = overrides_item_data.to_dict()
                overrides.append(overrides_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if defaults is not UNSET:
            field_dict["Defaults"] = defaults
        if overrides is not UNSET:
            field_dict["Overrides"] = overrides

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.model_alert_threshold_input import ModelAlertThresholdInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _defaults = d.pop("Defaults", UNSET)
        defaults: ModelAlertThresholdInput | Unset
        if isinstance(_defaults, Unset):
            defaults = UNSET
        else:
            defaults = ModelAlertThresholdInput.from_dict(_defaults)

        _overrides = d.pop("Overrides", UNSET)
        overrides: list[ModelAlertThresholdInput] | Unset = UNSET
        if _overrides is not UNSET:
            overrides = []
            for overrides_item_data in _overrides:
                overrides_item = ModelAlertThresholdInput.from_dict(overrides_item_data)

                overrides.append(overrides_item)

        model_alert_thresholds_input = cls(
            defaults=defaults,
            overrides=overrides,
        )

        model_alert_thresholds_input.additional_properties = d
        return model_alert_thresholds_input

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
