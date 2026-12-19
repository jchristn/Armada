from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.judge_strength_policy_enum import JudgeStrengthPolicyEnum
from ..models.scope_enum import ScopeEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.pipeline_stage import PipelineStage


T = TypeVar("T", bound="Pipeline")

_WIRE_NAMES = camel_names(
    "Id",
    "Scope",
    "Name",
    "Stages",
    "IsBuiltIn",
    "Active",
    "IsComposed",
    "CreatedUtc",
    "LastUpdateUtc",
    "TenantId",
    "UserId",
    "Description",
    "JudgeStrength",
    "MaxArchitectSlices",
    "MaxParallelSlices",
    "ComposedByEmployeeId",
    "ComposedForVoyageId",
)


@_attrs_define
class Pipeline:
    """
    Attributes:
        id (str):
        scope (ScopeEnum):
        name (str):
        stages (list[PipelineStage]):
        is_built_in (bool):
        active (bool):
        is_composed (bool):
        created_utc (datetime.datetime):
        last_update_utc (datetime.datetime):
        tenant_id (None | str | Unset):
        user_id (None | str | Unset):
        description (None | str | Unset):
        judge_strength (JudgeStrengthPolicyEnum | None | Unset):
        max_architect_slices (int | None | Unset):
        max_parallel_slices (int | None | Unset):
        composed_by_employee_id (None | str | Unset):
        composed_for_voyage_id (None | str | Unset):
    """

    id: str
    scope: ScopeEnum
    name: str
    stages: list[PipelineStage]
    is_built_in: bool
    active: bool
    is_composed: bool
    created_utc: datetime.datetime
    last_update_utc: datetime.datetime
    tenant_id: None | str | Unset = UNSET
    user_id: None | str | Unset = UNSET
    description: None | str | Unset = UNSET
    judge_strength: JudgeStrengthPolicyEnum | None | Unset = UNSET
    max_architect_slices: int | None | Unset = UNSET
    max_parallel_slices: int | None | Unset = UNSET
    composed_by_employee_id: None | str | Unset = UNSET
    composed_for_voyage_id: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        scope = self.scope.value

        name = self.name

        stages = []
        for stages_item_data in self.stages:
            stages_item = stages_item_data.to_dict()
            stages.append(stages_item)

        is_built_in = self.is_built_in

        active = self.active

        is_composed = self.is_composed

        created_utc = utc_text(self.created_utc)

        last_update_utc = utc_text(self.last_update_utc)

        tenant_id: None | str | Unset
        if isinstance(self.tenant_id, Unset):
            tenant_id = UNSET
        else:
            tenant_id = self.tenant_id

        user_id: None | str | Unset
        if isinstance(self.user_id, Unset):
            user_id = UNSET
        else:
            user_id = self.user_id

        description: None | str | Unset
        if isinstance(self.description, Unset):
            description = UNSET
        else:
            description = self.description

        judge_strength: None | str | Unset
        if isinstance(self.judge_strength, Unset):
            judge_strength = UNSET
        elif isinstance(self.judge_strength, JudgeStrengthPolicyEnum):
            judge_strength = self.judge_strength.value
        else:
            judge_strength = self.judge_strength

        max_architect_slices: int | None | Unset
        if isinstance(self.max_architect_slices, Unset):
            max_architect_slices = UNSET
        else:
            max_architect_slices = self.max_architect_slices

        max_parallel_slices: int | None | Unset
        if isinstance(self.max_parallel_slices, Unset):
            max_parallel_slices = UNSET
        else:
            max_parallel_slices = self.max_parallel_slices

        composed_by_employee_id: None | str | Unset
        if isinstance(self.composed_by_employee_id, Unset):
            composed_by_employee_id = UNSET
        else:
            composed_by_employee_id = self.composed_by_employee_id

        composed_for_voyage_id: None | str | Unset
        if isinstance(self.composed_for_voyage_id, Unset):
            composed_for_voyage_id = UNSET
        else:
            composed_for_voyage_id = self.composed_for_voyage_id

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "Scope": scope,
                "Name": name,
                "Stages": stages,
                "IsBuiltIn": is_built_in,
                "Active": active,
                "IsComposed": is_composed,
                "CreatedUtc": created_utc,
                "LastUpdateUtc": last_update_utc,
            }
        )
        if tenant_id is not UNSET:
            field_dict["TenantId"] = tenant_id
        if user_id is not UNSET:
            field_dict["UserId"] = user_id
        if description is not UNSET:
            field_dict["Description"] = description
        if judge_strength is not UNSET:
            field_dict["JudgeStrength"] = judge_strength
        if max_architect_slices is not UNSET:
            field_dict["MaxArchitectSlices"] = max_architect_slices
        if max_parallel_slices is not UNSET:
            field_dict["MaxParallelSlices"] = max_parallel_slices
        if composed_by_employee_id is not UNSET:
            field_dict["ComposedByEmployeeId"] = composed_by_employee_id
        if composed_for_voyage_id is not UNSET:
            field_dict["ComposedForVoyageId"] = composed_for_voyage_id

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.pipeline_stage import PipelineStage  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        scope = ScopeEnum(d.pop("Scope"))

        name = d.pop("Name")

        stages = []
        _stages = d.pop("Stages")
        for stages_item_data in _stages:
            stages_item = PipelineStage.from_dict(stages_item_data)

            stages.append(stages_item)

        is_built_in = d.pop("IsBuiltIn")

        active = d.pop("Active")

        is_composed = d.pop("IsComposed")

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        last_update_utc = datetime.datetime.fromisoformat(d.pop("LastUpdateUtc"))

        def _parse_tenant_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        tenant_id = _parse_tenant_id(d.pop("TenantId", UNSET))

        def _parse_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        user_id = _parse_user_id(d.pop("UserId", UNSET))

        def _parse_description(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        description = _parse_description(d.pop("Description", UNSET))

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

        def _parse_max_architect_slices(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_architect_slices = _parse_max_architect_slices(d.pop("MaxArchitectSlices", UNSET))

        def _parse_max_parallel_slices(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        max_parallel_slices = _parse_max_parallel_slices(d.pop("MaxParallelSlices", UNSET))

        def _parse_composed_by_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        composed_by_employee_id = _parse_composed_by_employee_id(d.pop("ComposedByEmployeeId", UNSET))

        def _parse_composed_for_voyage_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        composed_for_voyage_id = _parse_composed_for_voyage_id(d.pop("ComposedForVoyageId", UNSET))

        pipeline = cls(
            id=id,
            scope=scope,
            name=name,
            stages=stages,
            is_built_in=is_built_in,
            active=active,
            is_composed=is_composed,
            created_utc=created_utc,
            last_update_utc=last_update_utc,
            tenant_id=tenant_id,
            user_id=user_id,
            description=description,
            judge_strength=judge_strength,
            max_architect_slices=max_architect_slices,
            max_parallel_slices=max_parallel_slices,
            composed_by_employee_id=composed_by_employee_id,
            composed_for_voyage_id=composed_for_voyage_id,
        )

        pipeline.additional_properties = d
        return pipeline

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
