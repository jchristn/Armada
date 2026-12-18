from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.escalation import Escalation
    from ..models.escalation_step import EscalationStep


T = TypeVar("T", bound="EscalationDetail")

_WIRE_NAMES = camel_names(
    "Escalation",
    "Steps",
)


@_attrs_define
class EscalationDetail:
    """
    Attributes:
        escalation (Escalation):
        steps (list[EscalationStep]):
    """

    escalation: Escalation
    steps: list[EscalationStep]
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        escalation = self.escalation.to_dict()

        steps = []
        for steps_item_data in self.steps:
            steps_item = steps_item_data.to_dict()
            steps.append(steps_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Escalation": escalation,
                "Steps": steps,
            }
        )

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.escalation import Escalation  # noqa: PLC0415
        from ..models.escalation_step import EscalationStep  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        escalation = Escalation.from_dict(d.pop("Escalation"))

        steps = []
        _steps = d.pop("Steps")
        for steps_item_data in _steps:
            steps_item = EscalationStep.from_dict(steps_item_data)

            steps.append(steps_item)

        escalation_detail = cls(
            escalation=escalation,
            steps=steps,
        )

        escalation_detail.additional_properties = d
        return escalation_detail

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
