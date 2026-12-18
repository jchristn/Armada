from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.pipeline import Pipeline
    from ..models.pipeline_composition_finding import PipelineCompositionFinding


T = TypeVar("T", bound="PipelineComposition")

_WIRE_NAMES = camel_names(
    "Valid",
    "Findings",
    "Stored",
    "Pipeline",
)


@_attrs_define
class PipelineComposition:
    """
    Attributes:
        valid (bool):
        findings (list[PipelineCompositionFinding]):
        stored (bool):
        pipeline (None | Pipeline | Unset):
    """

    valid: bool
    findings: list[PipelineCompositionFinding]
    stored: bool
    pipeline: None | Pipeline | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.pipeline import Pipeline  # noqa: PLC0415

        valid = self.valid

        findings = []
        for findings_item_data in self.findings:
            findings_item = findings_item_data.to_dict()
            findings.append(findings_item)

        stored = self.stored

        pipeline: dict[str, Any] | None | Unset
        if isinstance(self.pipeline, Unset):
            pipeline = UNSET
        elif isinstance(self.pipeline, Pipeline):
            pipeline = self.pipeline.to_dict()
        else:
            pipeline = self.pipeline

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Valid": valid,
                "Findings": findings,
                "Stored": stored,
            }
        )
        if pipeline is not UNSET:
            field_dict["Pipeline"] = pipeline

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.pipeline import Pipeline  # noqa: PLC0415
        from ..models.pipeline_composition_finding import PipelineCompositionFinding  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        valid = d.pop("Valid")

        findings = []
        _findings = d.pop("Findings")
        for findings_item_data in _findings:
            findings_item = PipelineCompositionFinding.from_dict(findings_item_data)

            findings.append(findings_item)

        stored = d.pop("Stored")

        def _parse_pipeline(data: object) -> None | Pipeline | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                pipeline_type_0 = Pipeline.from_dict(data)

                return pipeline_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(None | Pipeline | Unset, data)

        pipeline = _parse_pipeline(d.pop("Pipeline", UNSET))

        pipeline_composition = cls(
            valid=valid,
            findings=findings,
            stored=stored,
            pipeline=pipeline,
        )

        pipeline_composition.additional_properties = d
        return pipeline_composition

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
