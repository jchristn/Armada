from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.routing_advice import RoutingAdvice
    from ..models.stage_resolution_line import StageResolutionLine


T = TypeVar("T", bound="StageResolutionPreview")

_WIRE_NAMES = camel_names(
    "PipelineId",
    "PipelineName",
    "Stages",
    "DispatchingEmployeeId",
    "RoutingAdvice",
)


@_attrs_define
class StageResolutionPreview:
    """
    Attributes:
        pipeline_id (str):
        pipeline_name (str):
        stages (list[StageResolutionLine]):
        dispatching_employee_id (None | str | Unset):
        routing_advice (None | RoutingAdvice | Unset):
    """

    pipeline_id: str
    pipeline_name: str
    stages: list[StageResolutionLine]
    dispatching_employee_id: None | str | Unset = UNSET
    routing_advice: None | RoutingAdvice | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.routing_advice import RoutingAdvice  # noqa: PLC0415

        pipeline_id = self.pipeline_id

        pipeline_name = self.pipeline_name

        stages = []
        for stages_item_data in self.stages:
            stages_item = stages_item_data.to_dict()
            stages.append(stages_item)

        dispatching_employee_id: None | str | Unset
        if isinstance(self.dispatching_employee_id, Unset):
            dispatching_employee_id = UNSET
        else:
            dispatching_employee_id = self.dispatching_employee_id

        routing_advice: dict[str, Any] | None | Unset
        if isinstance(self.routing_advice, Unset):
            routing_advice = UNSET
        elif isinstance(self.routing_advice, RoutingAdvice):
            routing_advice = self.routing_advice.to_dict()
        else:
            routing_advice = self.routing_advice

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "PipelineId": pipeline_id,
                "PipelineName": pipeline_name,
                "Stages": stages,
            }
        )
        if dispatching_employee_id is not UNSET:
            field_dict["DispatchingEmployeeId"] = dispatching_employee_id
        if routing_advice is not UNSET:
            field_dict["RoutingAdvice"] = routing_advice

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.routing_advice import RoutingAdvice  # noqa: PLC0415
        from ..models.stage_resolution_line import StageResolutionLine  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        pipeline_id = d.pop("PipelineId")

        pipeline_name = d.pop("PipelineName")

        stages = []
        _stages = d.pop("Stages")
        for stages_item_data in _stages:
            stages_item = StageResolutionLine.from_dict(stages_item_data)

            stages.append(stages_item)

        def _parse_dispatching_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        dispatching_employee_id = _parse_dispatching_employee_id(d.pop("DispatchingEmployeeId", UNSET))

        def _parse_routing_advice(data: object) -> None | RoutingAdvice | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                routing_advice_type_0 = RoutingAdvice.from_dict(data)

                return routing_advice_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | RoutingAdvice | Unset, data)

        routing_advice = _parse_routing_advice(d.pop("RoutingAdvice", UNSET))

        stage_resolution_preview = cls(
            pipeline_id=pipeline_id,
            pipeline_name=pipeline_name,
            stages=stages,
            dispatching_employee_id=dispatching_employee_id,
            routing_advice=routing_advice,
        )

        stage_resolution_preview.additional_properties = d
        return stage_resolution_preview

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
