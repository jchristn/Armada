from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.judge_strength_policy_enum import JudgeStrengthPolicyEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.pipeline_stage_input import PipelineStageInput


T = TypeVar("T", bound="PipelineComposeRequest")

_WIRE_NAMES = camel_names(
    "Description",
    "Stages",
    "JudgeStrength",
)


@_attrs_define
class PipelineComposeRequest:
    """
    Attributes:
        description (None | str | Unset):
        stages (list[PipelineStageInput] | Unset):
        judge_strength (JudgeStrengthPolicyEnum | None | Unset):
    """

    description: None | str | Unset = UNSET
    stages: list[PipelineStageInput] | Unset = UNSET
    judge_strength: JudgeStrengthPolicyEnum | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        stages: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.stages, Unset):
            stages = []
            for stages_item_data in self.stages:
                stages_item = stages_item_data.to_dict()
                stages.append(stages_item)

        judge_strength: None | str | Unset
        if isinstance(self.judge_strength, Unset):
            judge_strength = UNSET
        elif isinstance(self.judge_strength, JudgeStrengthPolicyEnum):
            judge_strength = self.judge_strength.value
        else:
            judge_strength = self.judge_strength

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if description is not UNSET:
            field_dict["Description"] = description
        if stages is not UNSET:
            field_dict["Stages"] = stages
        if judge_strength is not UNSET:
            field_dict["JudgeStrength"] = judge_strength

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.pipeline_stage_input import PipelineStageInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

        _stages = d.pop("Stages", UNSET)
        stages: list[PipelineStageInput] | Unset = UNSET
        if _stages is not UNSET:
            stages = []
            for stages_item_data in _stages:
                stages_item = PipelineStageInput.from_dict(stages_item_data)

                stages.append(stages_item)

        def _parse_judge_strength(data: object) -> JudgeStrengthPolicyEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                judge_strength_type_0 = JudgeStrengthPolicyEnum(data)

                return judge_strength_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(JudgeStrengthPolicyEnum | None | Unset, data)

        judge_strength = _parse_judge_strength(d.pop("JudgeStrength", UNSET))

        pipeline_compose_request = cls(
            description=description,
            stages=stages,
            judge_strength=judge_strength,
        )

        pipeline_compose_request.additional_properties = d
        return pipeline_compose_request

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
