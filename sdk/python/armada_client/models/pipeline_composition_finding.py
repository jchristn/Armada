from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.pipeline_composition_rule_enum import PipelineCompositionRuleEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="PipelineCompositionFinding")

_WIRE_NAMES = camel_names(
    "Rule",
    "Message",
    "StageOrder",
)


@_attrs_define
class PipelineCompositionFinding:
    """
    Attributes:
        rule (PipelineCompositionRuleEnum):
        message (str):
        stage_order (int | None | Unset):
    """

    rule: PipelineCompositionRuleEnum
    message: str
    stage_order: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        rule = self.rule.value

        message = self.message

        stage_order: int | None | Unset
        if isinstance(self.stage_order, Unset):
            stage_order = UNSET
        else:
            stage_order = self.stage_order

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Rule": rule,
                "Message": message,
            }
        )
        if stage_order is not UNSET:
            field_dict["StageOrder"] = stage_order

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        rule = PipelineCompositionRuleEnum(d.pop("Rule"))

        message = d.pop("Message")

        def _parse_stage_order(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        stage_order = _parse_stage_order(d.pop("StageOrder", UNSET))

        pipeline_composition_finding = cls(
            rule=rule,
            message=message,
            stage_order=stage_order,
        )

        pipeline_composition_finding.additional_properties = d
        return pipeline_composition_finding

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
