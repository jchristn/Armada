from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.model_probe_depth_enum import ModelProbeDepthEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="EvaluateCaptainRequest")

_WIRE_NAMES = camel_names(
    "CaptainId",
    "ModelEndpointId",
    "Depth",
    "EvaluatorCaptainId",
    "Packs",
    "Employees",
    "RunCount",
)


@_attrs_define
class EvaluateCaptainRequest:
    """
    Attributes:
        captain_id (None | str | Unset):
        model_endpoint_id (None | str | Unset):
        depth (ModelProbeDepthEnum | Unset):
        evaluator_captain_id (None | str | Unset):
        packs (list[str] | None | Unset):
        employees (list[str] | None | Unset):
        run_count (int | None | Unset):
    """

    captain_id: None | str | Unset = UNSET
    model_endpoint_id: None | str | Unset = UNSET
    depth: ModelProbeDepthEnum | Unset = UNSET
    evaluator_captain_id: None | str | Unset = UNSET
    packs: list[str] | None | Unset = UNSET
    employees: list[str] | None | Unset = UNSET
    run_count: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        captain_id: None | str | Unset
        if isinstance(self.captain_id, Unset):
            captain_id = UNSET
        else:
            captain_id = self.captain_id

        model_endpoint_id: None | str | Unset
        if isinstance(self.model_endpoint_id, Unset):
            model_endpoint_id = UNSET
        else:
            model_endpoint_id = self.model_endpoint_id

        depth: str | Unset = UNSET
        if not isinstance(self.depth, Unset):
            depth = self.depth.value

        evaluator_captain_id: None | str | Unset
        if isinstance(self.evaluator_captain_id, Unset):
            evaluator_captain_id = UNSET
        else:
            evaluator_captain_id = self.evaluator_captain_id

        packs: list[str] | None | Unset
        if isinstance(self.packs, Unset):
            packs = UNSET
        elif isinstance(self.packs, list):
            packs = self.packs

        else:
            packs = self.packs

        employees: list[str] | None | Unset
        if isinstance(self.employees, Unset):
            employees = UNSET
        elif isinstance(self.employees, list):
            employees = self.employees

        else:
            employees = self.employees

        run_count: int | None | Unset
        if isinstance(self.run_count, Unset):
            run_count = UNSET
        else:
            run_count = self.run_count

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if captain_id is not UNSET:
            field_dict["CaptainId"] = captain_id
        if model_endpoint_id is not UNSET:
            field_dict["ModelEndpointId"] = model_endpoint_id
        if depth is not UNSET:
            field_dict["Depth"] = depth
        if evaluator_captain_id is not UNSET:
            field_dict["EvaluatorCaptainId"] = evaluator_captain_id
        if packs is not UNSET:
            field_dict["Packs"] = packs
        if employees is not UNSET:
            field_dict["Employees"] = employees
        if run_count is not UNSET:
            field_dict["RunCount"] = run_count

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        captain_id = _parse_captain_id(d.pop("CaptainId", UNSET))

        def _parse_model_endpoint_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model_endpoint_id = _parse_model_endpoint_id(d.pop("ModelEndpointId", UNSET))

        _depth = d.pop("Depth", UNSET)
        depth: ModelProbeDepthEnum | Unset
        if isinstance(_depth, Unset):
            depth = UNSET
        else:
            depth = ModelProbeDepthEnum(_depth)

        def _parse_evaluator_captain_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        evaluator_captain_id = _parse_evaluator_captain_id(d.pop("EvaluatorCaptainId", UNSET))

        def _parse_packs(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                packs_type_0 = cast(list[str], data)

                return packs_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        packs = _parse_packs(d.pop("Packs", UNSET))

        def _parse_employees(data: object) -> list[str] | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, list):
                    raise TypeError()
                employees_type_0 = cast(list[str], data)

                return employees_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(list[str] | None | Unset, data)

        employees = _parse_employees(d.pop("Employees", UNSET))

        def _parse_run_count(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        run_count = _parse_run_count(d.pop("RunCount", UNSET))

        evaluate_captain_request = cls(
            captain_id=captain_id,
            model_endpoint_id=model_endpoint_id,
            depth=depth,
            evaluator_captain_id=evaluator_captain_id,
            packs=packs,
            employees=employees,
            run_count=run_count,
        )

        evaluate_captain_request.additional_properties = d
        return evaluate_captain_request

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
